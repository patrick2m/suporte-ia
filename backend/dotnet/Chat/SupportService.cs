using SuporteIa.Api.Ai;
using SuporteIa.Api.Search;
using System.Diagnostics;

namespace SuporteIa.Api.Chat;

public record ChatRequest(string Question);
public record ChatSource(string Source, string Section);
public record ChatAnswer(string Answer, List<ChatSource> Sources);

public class SupportService(SearchService search, IChatService chat, ILogger<SupportService> logger)
{
  private const string NotFound = "Não encontrei essa informação na documentação.";
  private const string SystemPrompt = $"""
  Você é o assistente de suporte da Fluxa, um aplicativo de gestão de tarefas.

  Regras:
  - Responda somente com informações que estão nos trechos da documentação.
  - Você pode tirar conclusões diretas do que está escrito. Se um trecho traz uma regra, um limite ou uma permissão ligada à pergunta, aplique ao caso do cliente e explique.
  - Nunca invente preços, prazos, limites ou funcionalidades.
  - Responda em português do Brasil, de forma curta e direta.

  Responda em JSON:
  - "trechos": números dos trechos que respondem à pergunta. Lista vazia se nenhum trata do assunto.
  - "resposta": a resposta ao cliente, baseada só nesses trechos. Texto vazio se a lista estiver vazia.
  """;

  private record ModelReply(List<int> Trechos, string Resposta);

  private static readonly object ReplySchema = new {
    type = "object",
    properties = new
    {
      trechos = new { type = "array", items = new { type = "integer" } },
      resposta = new { type = "string" }
    },
    required = new[] { "trechos", "resposta" }
  };

  public async Task<ChatAnswer> AnswerAsync(string question, CancellationToken ct)
  {
    var watch = Stopwatch.StartNew();

    var chunks = await search.SearchAsync(question, top: 4, ct);

    var context = string.Join("\n\n", chunks.Select((c, i) => $"[{i + 1}] {c.Content}"));

    var userPrompt = $"""
    Trechos da documentação:

    {context}

    Pergunta do cliente: {question}
    """;

    var reply = await chat.CompleteAsync<ModelReply>(SystemPrompt, userPrompt, ReplySchema, ct);

    var sources = reply.Trechos
      .Distinct()
      .Where(n => n >= 1 && n <= chunks.Count)
      .Select(n => new ChatSource(chunks[n - 1].Source, chunks[n - 1].Section))
      .ToList();

    logger.LogInformation("Chat em {ElapsedMs} ms, {SourceCount} fontes, melhor distância {Distance:F3}",
      watch.ElapsedMilliseconds, sources.Count, chunks.FirstOrDefault()?.Distance);

    if (sources.Count == 0 || string.IsNullOrWhiteSpace(reply.Resposta))
    {
      logger.LogWarning("Pergunta sem resposta: {Question}", question);
      return new ChatAnswer(NotFound, []);
    }

    return new ChatAnswer(reply.Resposta, sources);
  }
}