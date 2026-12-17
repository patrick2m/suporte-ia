namespace SuporteIa.Api.Ai;

public interface IChatService
{
  Task<T> CompleteAsync<T>(string systemPrompt, string userPrompt, object schema, CancellationToken ct);
  IAsyncEnumerable<string> StreamAsync(string systemPrompt, string userPrompt, object schema, CancellationToken ct);
}