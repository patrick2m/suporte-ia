namespace SuporteIa.Api.Data;

using Pgvector;

public class DocumentChunk
{
  public int Id { get; set; }
  public string Source { get; set; } = "";
  public int Position { get; set; }
  public string Section { get; set; } = "";
  public string Content { get; set; } = "";
  public Vector? Embedding { get; set; }
  public string ContentHash { get; set; } = "";
}