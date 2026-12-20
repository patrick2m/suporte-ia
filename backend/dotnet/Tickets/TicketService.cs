using SuporteIa.Api.Chat;
using SuporteIa.Api.Data;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace SuporteIa.Api.Tickets;

public record TicketRequest(string Email, string Question, List<ChatTurn>? History = null);
public record TicketCreated(int Id);

public class TicketService(AppDbContext db, ILogger<TicketService> logger)
{
  private static readonly Regex Email = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$");

  public static string? Validate(TicketRequest request)
  {
    if (request.Email is not { Length: <= 200 } || !Email.IsMatch(request.Email.Trim()))
      return "informe um e-mail válido";
    if (string.IsNullOrWhiteSpace(request.Question) || request.Question.Length > 500)
      return "a pergunta deve ter até 500 caracteres";
    if (request.History is { Count: > 10 } || request.History?.Any(t => t.Question.Length > 500 || t.Answer.Length > 2000) == true)
      return "histórico grande demais";
    return null;
  }

  public async Task<TicketCreated> CreateAsync(TicketRequest request, CancellationToken ct)
  {
    var ticket = new Ticket
    {
      Email = request.Email.Trim(),
      Question = request.Question.Trim(),
      Conversation = JsonSerializer.Serialize(request.History ?? [], JsonSerializerOptions.Web)
    };

    db.Tickets.Add(ticket);
    await db.SaveChangesAsync(ct);
    logger.LogInformation("Chamado {Id} aberto: {Question}", ticket.Id, ticket.Question);

    return new TicketCreated(ticket.Id);
  }
}