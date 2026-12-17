namespace SuporteIa.Api.Ai;

public interface IChatService
{
  Task<string> CompleteAsync(string systemPrompt, string userPrompt, CancellationToken ct);
}