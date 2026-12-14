namespace SuporteIa.Api.Data;

public class DocumentChunk
{
  public int Id { get; set; }
  public string Source { get; set; } = "";
  public int Position { get; set; }
  public string Section { get; set; } = "";
  public string Content { get; set; } = "";
}