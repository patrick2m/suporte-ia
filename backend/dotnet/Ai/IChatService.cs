namespace SuporteIa.Api.Ai;

public interface IChatService
{
  Task<T> CompleteAsync<T>(string systemPrompt, string userPrompt, object schema, CancellationToken ct);
}