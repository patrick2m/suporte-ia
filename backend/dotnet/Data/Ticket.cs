namespace SuporteIa.Api.Data;

public class Ticket
{
  public int Id { get; set; }
  public string Email { get; set; } = "";
  public string Question { get; set; } = "";
  public string Conversation { get; set; } = "[]";
  public DateTimeOffset CreatedAt { get; set; }
}