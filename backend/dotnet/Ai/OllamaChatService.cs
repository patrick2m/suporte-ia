using System.Text.Json;
namespace SuporteIa.Api.Ai;

public class OllamaChatService(HttpClient http, IConfiguration config) : IChatService
{
  private readonly string _model = config["Ollama:ChatModel"]!;

  public async Task<T> CompleteAsync<T>(string systemPrompt, string userPrompt, object schema, CancellationToken ct)
  {
    var response = await http.PostAsJsonAsync("/api/chat", new {
      model = _model,
      stream = false,
      think = false,
      keep_alive = "30m",
      format = schema,
      options = new { temperature = 0, num_predict = 500 },
      messages = new[]
      {
        new { role = "system", content = systemPrompt },
        new { role = "user", content = userPrompt}
      }
    }, ct);
    response.EnsureSuccessStatusCode();
    var body = await response.Content.ReadFromJsonAsync<ChatResponse>(ct);
    return JsonSerializer.Deserialize<T>(body!.Message.Content, JsonSerializerOptions.Web)!;  }

  private record ChatResponse(ChatMessage Message);
  private record ChatMessage(string Content);
}