namespace SuporteIa.Api.Ai;

public class OllamaEmbeddingService(HttpClient http, IConfiguration config) : IEmbeddingService
{
  private readonly string _model = config["Ollama:EmbeddingModel"]!;

  public Task<IReadOnlyList<float[]>> EmbedDocumentAsync(IReadOnlyList<string> texts, CancellationToken ct) 
    => EmbedAsync(texts.Select(t => $"search_document: {t}"), ct);

  public async Task<float[]> EmbedQueryAsync(string text, CancellationToken ct)
    => (await EmbedAsync([$"search_query: {text}"], ct))[0];

  private async Task<IReadOnlyList<float[]>> EmbedAsync(IEnumerable<string> inputs, CancellationToken ct)
  {
    var response = await http.PostAsJsonAsync("/api/embed", new { model = _model, input = inputs }, ct);
    response.EnsureSuccessStatusCode();

    var body = await response.Content.ReadFromJsonAsync<EmbedResponse>(ct);
    return body!.Embeddings;
  }

  private record EmbedResponse(List<float[]> Embeddings);
}