namespace SuporteIa.Api.Ai;

public class OllamaChatService(HttpClient http, IConfiguration config) : IChatService
{
  private readonly string _model = config["Ollama:ChatModel"]!;

  public async Task<string> CompleteAsync(string systemPrompt, string userPrompt, CancellationToken ct)
  {
    var response = await http.PostAsJsonAsync("/api/chat", new {
      model = _model,
      stream = false,
      options = new { temperature = 0 },
      messages = new[]
      {
        new { role = "system", content = systemPrompt },
        new { role = "user", content = userPrompt}
      }
    }, ct);
    response.EnsureSuccessStatusCode();
    var body = await response.Content.ReadFromJsonAsync<ChatResponse>(ct);
    return body!.Message.Content.Trim();
  }

  private record ChatResponse(ChatMessage Message);
  private record ChatMessage(string Content);
}