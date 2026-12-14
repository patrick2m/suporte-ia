using Microsoft.EntityFrameworkCore;
using SuporteIa.Api.Data;

namespace SuporteIa.Api.Ingestion;

public record IngestionResult(int Files, int Chunks);

public class IngestionService(AppDbContext db, IConfiguration config, IWebHostEnvironment env)
{
  public async Task<IngestionResult> IngestAllAsync(CancellationToken ct)
  {
    var folder = Path.GetFullPath(Path.Combine(env.ContentRootPath, config["KnowledgeBase:Path"]!));
    var files = Directory.GetFiles(folder, "*.md");
    var sources = files.Select(Path.GetFileName).ToList();

    await using var tx = await db.Database.BeginTransactionAsync(ct);
    await db.Chunks
      .Where(c => !sources.Contains(c.Source))
      .ExecuteDeleteAsync(ct);
    
    var total = 0;
    foreach (var file in files)
    {
      var source = Path.GetFileName(file);
      var drafts = MarkdownChunker.Split(await File.ReadAllTextAsync(file, ct));

      await db.Chunks.Where(c => c.Source == source).ExecuteDeleteAsync(ct);

      db.Chunks.AddRange(drafts.Select(d => new DocumentChunk
      {
        Source = source,
        Position = d.Position,
        Section = d.Section,
        Content = d.Content
      }));
      total += drafts.Count;
    }

    await db.SaveChangesAsync(ct);
    await tx.CommitAsync(ct);

    return new IngestionResult(files.Length, total);
  }
}
