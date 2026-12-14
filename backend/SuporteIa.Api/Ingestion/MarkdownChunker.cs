namespace SuporteIa.Api.Ingestion;

public record ChunkDraft(int Position, string Section, string Content);

public static class MarkdownChunker
{
  public static List<ChunkDraft> Split(string markdown)
  {
    var lines = markdown.ReplaceLineEndings("\n").Split('\n');
    var title = "";
    var section = "";
    var body = new List<string>();
    var chunks = new List<ChunkDraft>();

    void Flush()
    {
      var text = string.Join('\n', body).Trim();
      body.Clear();
      if (text.Length == 0) return;

      var header = section == title ? title : $"{title} > {section}";
      chunks.Add(new ChunkDraft(chunks.Count, section, $"{header}\n\n{text}"));
    }

    foreach (var line in lines)
    {
      if (line.StartsWith("# "))
      {
        title = line[2..].Trim();
        section = title;
      }
      else if (line.StartsWith("## "))
      {
        Flush();
        section = line[3..].Trim();
      }
      else
      {
        body.Add(line);
      }
    }
    
    Flush();
    return chunks;
  }
}