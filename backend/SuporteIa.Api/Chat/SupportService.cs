using SuporteIa.Api.Ai;
using SuporteIa.Api.Search;

namespace SuporteIa.Api.Chat;

public record ChatRequest(string Question);
public record ChatSource(string Source, string Section);
public record ChatAnswer(string Answer, List<ChatSource> Sources);

public class SupportService(SearchService search, IChatService chat)
{
  private const string NotFound = "Não encontrei essa informação na documentação.";
  private const string SystemPrompt = $"""
  Você é o assistente de suporte da Fluxa, um aplicativo de gestão de tarefas.

  Regras:
  - Responda somente com informações que estão nos trechos da documentação.
  - Se os trechos dizem que algo não existe, não é permitido ou tem uma condição, isso é uma resposta: explique.
  - Só se nenhum trecho tratar do assunto, diga apenas: "{NotFound}"
  - Nunca invente preços, prazos, limites ou funcionalidades.
  - Responda em português do Brasil, de forma curta e direta.
  """;

  public async Task<ChatAnswer> AnswerAsync(string question, CancellationToken ct)
  {
    var chunks = await search.SearchAsync(question, top: 4, ct);
    
    var context = string.Join("\n\n---\n\n", chunks.Select(c => c.Content));
    var userPrompt = $"""
    Trechos da documentação:

    {context}

    Pergunta do cliente: {question}
    """;

    var answer = await chat.CompleteAsync(SystemPrompt, userPrompt, ct);
    if (answer.Contains(NotFound)) return new ChatAnswer(NotFound, []);

    var sources = chunks.Select(c => new ChatSource(c.Source, c.Section)).ToList();
    return new ChatAnswer(answer, sources);
  }
}