using SuporteIa.Api.Ai;
using SuporteIa.Api.Search;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace SuporteIa.Api.Chat;

public record ChatTurn(string Question, string Answer);
public record ChatRequest(string Question, List<ChatTurn>? History = null);
public record ChatSource(string Source, string Section);
public record ChatAnswer(string Answer, List<ChatSource> Sources);
public record ChatEvent(string? Text = null, List<ChatSource>? Sources = null);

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

  internal record ModelReply(List<int> Trechos, string Resposta);

  private static readonly object ReplySchema = new {
    type = "object",
    properties = new
    {
      trechos = new { type = "array", items = new { type = "integer" } },
      resposta = new { type = "string" }
    },
    required = new[] { "trechos", "resposta" }
  };

  public async Task<ChatAnswer> AnswerAsync(string question, List<ChatTurn>? history, CancellationToken ct)
  {
    var watch = Stopwatch.StartNew();
    question = await RewriteAsync(question, history, ct);
    var chunks = await search.SearchAsync(question, top: 4, ct);

    var reply = await chat.CompleteAsync<ModelReply>(SystemPrompt, BuildPrompt(chunks, question), ReplySchema, ct);
    var sources = BuildSources(reply, chunks);

    logger.LogInformation("Chat em {ElapsedMs} ms, {SourceCount} fontes, melhor distância {Distance:F3}",
      watch.ElapsedMilliseconds, sources.Count, chunks.FirstOrDefault()?.Distance);

    if (sources.Count == 0 || string.IsNullOrWhiteSpace(reply.Resposta))
    {
      logger.LogWarning("Pergunta sem resposta: {Question}", question);
      return new ChatAnswer(NotFound, []);
    }

    return new ChatAnswer(reply.Resposta, sources);
  }

  public async IAsyncEnumerable<ChatEvent> StreamAsync(string question, List<ChatTurn>? history, [EnumeratorCancellation] CancellationToken ct)
  {
    question = await RewriteAsync(question, history, ct);
    var chunks = await search.SearchAsync(question, top: 4, ct);
    var json = "";
    var sent = 0;
    List<ChatSource> sources = [];

    await foreach (var piece in chat.StreamAsync(SystemPrompt, BuildPrompt(chunks, question), ReplySchema, ct))
    {
      json += piece;
      if (ParsePartial(json) is not { } reply) continue;

      sources = BuildSources(reply, chunks);
      if (sources.Count == 0) break;
      if (reply.Resposta.Length == sent) continue;

      yield return new ChatEvent(Text: reply.Resposta[sent..]);
      sent = reply.Resposta.Length;
    }

    if (sent == 0)
    {
      logger.LogWarning("Pergunta sem resposta: {Question}", question);
      sources = [];
      yield return new ChatEvent(Text: NotFound);
    }

    yield return new ChatEvent(Sources: sources);
  }

  private static string BuildPrompt(List<SearchResult> chunks, string question)
  {
    var context = string.Join("\n\n", chunks.Select((c, i) => $"[{i + 1}] {c.Content}"));

    return $"""
    Trechos da documentação:

    {context}

    Pergunta do cliente: {question}
    """;
  }

  private static List<ChatSource> BuildSources(ModelReply reply, List<SearchResult> chunks) 
    => reply.Trechos
      .Distinct()
      .Where(n => n >= 1 && n <= chunks.Count)
      .Select(n => new ChatSource(chunks[n - 1].Source, chunks[n - 1].Section))
      .ToList();
  
  private static readonly Regex PartialJson = new(
        """^\s*\{\s*"trechos"\s*:\s*\[[\d\s,]*\]\s*,\s*"resposta"\s*:\s*"(?:[^"\\]|\\u[dD][89abAB]..\\u.{4}|\\u(?![dD][89abAB]).{4}|\\[^u])*""");

  internal static ModelReply? ParsePartial(string json)
  {
    var match = PartialJson.Match(json);
    return match.Success ? JsonSerializer.Deserialize<ModelReply>(match.Value + "\"}", JsonSerializerOptions.Web) : null;
  }

  private const string RewritePrompt = """
  Você reescreve a última pergunta de um cliente para que ela faça sentido sozinha, sem a conversa.

  Regras:
  - Troque palavras como "ele", "isso" ou "e o outro" pelo assunto da pergunta mais recente.
  - Se a última pergunta já faz sentido sozinha ou muda de assunto, devolva-a sem alterar nada.
  - Não responda à pergunta e não acrescente informações.

  Responda em JSON, com a pergunta reescrita em "pergunta".
  """;

  private record RewriteReply(string Pergunta);

  private static readonly object RewriteSchema = new
  {
    type = "object",
    properties = new { pergunta = new { type = "string" } },
    required = new[] { "pergunta" }
  };

  private async Task<string> RewriteAsync(string question, List<ChatTurn>? history, CancellationToken ct)
  {
    if (history is not { Count: > 0 }) return question;

    var turns = history.TakeLast(3).Select(t => $"Cliente: {Cut(t.Question)}\nAssistente: {Cut(t.Answer)}");
    var prompt = $"Conversa:\n{string.Join("\n", turns)}\n\nÚltima pergunta: {question}";

    var reply = await chat.CompleteAsync<RewriteReply>(RewritePrompt, prompt, RewriteSchema, ct);
    logger.LogInformation("Pergunta reescrita: {Original} -> {Rewritten}", question, reply.Pergunta);

    return string.IsNullOrWhiteSpace(reply.Pergunta) ? question : reply.Pergunta;
  }

  private static string Cut(string text) => text.Length > 500 ? text[..500] : text;
}