using Microsoft.EntityFrameworkCore;
using Pgvector;
using Pgvector.EntityFrameworkCore;
using SuporteIa.Api.Ai;
using SuporteIa.Api.Data;

namespace SuporteIa.Api.Search;

public record SearchResult(string Source, string Section, string Content, double Distance);

public class SearchService(AppDbContext db, IEmbeddingService embeddings)
{
  public async Task<List<SearchResult>> SearchAsync(string question, int top, CancellationToken ct)
  {
    var vector = new Vector(await embeddings.EmbedQueryAsync(question, ct));

    return await db.Chunks
      .Where(c => c.Embedding != null)
      .Select(c => new { Chunk = c, Distance = c.Embedding!.CosineDistance(vector) })
      .OrderBy(x => x.Distance)
      .Take(top)
      .Select(x => new SearchResult(x.Chunk.Source, x.Chunk.Section, x.Chunk.Content, x.Distance))
      .ToListAsync(ct);
  }
}