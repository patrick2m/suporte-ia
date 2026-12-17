namespace SuporteIa.Api.Ai;

public interface IEmbeddingService
{
  Task<IReadOnlyList<float[]>> EmbedDocumentAsync(IReadOnlyList<string> texts, CancellationToken ct);
  Task<float[]> EmbedQueryAsync(string text, CancellationToken ct);
  string ModelName { get; }
}