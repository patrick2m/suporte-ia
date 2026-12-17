using System.Text.Json;
using System.Runtime.CompilerServices;

namespace SuporteIa.Api.Ai;

public class OllamaChatService(HttpClient http, IConfiguration config) : IChatService
{
  private readonly string _model = config["Ollama:ChatModel"]!;

  public async Task<T> CompleteAsync<T>(string systemPrompt, string userPrompt, object schema, CancellationToken ct)
  {
    var response = await http.PostAsJsonAsync("/api/chat", BuildBody(systemPrompt, userPrompt, schema, stream:false), ct);
    response.EnsureSuccessStatusCode();
    var body = await response.Content.ReadFromJsonAsync<ChatResponse>(ct);
    return JsonSerializer.Deserialize<T>(body!.Message.Content, JsonSerializerOptions.Web)!;
  }

  public async IAsyncEnumerable<string> StreamAsync(
    string systemPrompt, string userPrompt, object schema, [EnumeratorCancellation] CancellationToken ct)
  {
    using var request = new HttpRequestMessage(HttpMethod.Post, "/api/chat")
    {
      Content = JsonContent.Create(BuildBody(systemPrompt, userPrompt, schema, stream: true))
    };
    using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
    response.EnsureSuccessStatusCode();

    using var reader = new StreamReader(await response.Content.ReadAsStreamAsync(ct));
    while (await reader.ReadLineAsync(ct) is { } line)
      yield return JsonSerializer.Deserialize<ChatResponse>(line, JsonSerializerOptions.Web)!.Message.Content;
  }

  private object BuildBody(string systemPrompt, string userPrompt, object schema, bool stream) => new
  {
    model = _model,
    stream,
    think = false,
    keep_alive = "30m",
    format = schema,
    options = new { temperature = 0, num_predict = 500 },
    messages = new[]
    {
      new { role = "system", content = systemPrompt },
      new { role = "user", content = userPrompt }
    }
  };

  private record ChatResponse(ChatMessage Message);
  private record ChatMessage(string Content);
}