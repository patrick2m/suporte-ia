using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Pgvector;
using SuporteIa.Api.Data;
using SuporteIa.Api.Ai;

namespace SuporteIa.Api.Ingestion;

public record IngestionResult(int Files, int Processed, int Skipped, int Chunks);

public class IngestionService(
  AppDbContext db, 
  IEmbeddingService embeddings,
  IConfiguration config,
  IWebHostEnvironment env)
{
  public async Task<IngestionResult> IngestAllAsync(CancellationToken ct)
  {
    var folder = Path.GetFullPath(Path.Combine(env.ContentRootPath, config["KnowledgeBase:Path"]!));
    var files = Directory.GetFiles(folder, "*.md");
    if (files.Length == 0)
      throw new InvalidOperationException($"nenhum arquivo .md encontrado em {folder}");
    var sources = files.Select(Path.GetFileName).ToList();

    var changedSources = new List<string>();
    var newChunks = new List<DocumentChunk>();

    foreach (var file in files)
    {
      var source = Path.GetFileName(file);
      var text = await File.ReadAllTextAsync(file, ct);
      var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{embeddings.ModelName}\n{text}")));

      var unchanged = await db.Chunks.AnyAsync(
        c => c.Source == source && c.ContentHash == hash && c.Embedding != null, ct);
      if (unchanged) continue;

      var drafts = MarkdownChunker.Split(text);
      var vectors = await embeddings.EmbedDocumentAsync(drafts.Select(d => d.Content).ToList(), ct);

      changedSources.Add(source);
      newChunks.AddRange(drafts.Select((d, i) => new DocumentChunk
      {
        Source = source,
        Position = d.Position,
        Section = d.Section,
        Content = d.Content,
        ContentHash = hash,
        Embedding = new Vector(vectors[i])
      }));
    }

    await using var tx = await db.Database.BeginTransactionAsync(ct);

    await db.Chunks
      .Where(c => !sources.Contains(c.Source) || changedSources.Contains(c.Source))
      .ExecuteDeleteAsync(ct);
    
    db.Chunks.AddRange(newChunks);
    await db.SaveChangesAsync(ct);
    await tx.CommitAsync(ct);

    return new IngestionResult(
      files.Length, changedSources.Count, files.Length - changedSources.Count, newChunks.Count);
  }
}
