using SuporteIa.Api.Chat;
using SuporteIa.Api.Tickets;

namespace SuporteIa.Api.Tests;

public class TicketServiceTests
{
  [Theory]
  [InlineData("ana@exemplo.com")]
  [InlineData(" ana@exemplo.com ")]
  [InlineData("ana.souza+fluxa@mail.exemplo.com.br")]
  public void AceitaEmailValido(string email)
  => Assert.Null(TicketService.Validate(new TicketRequest(email, "tem app?")));

  [Theory]
  [InlineData(null)]
  [InlineData("")]
  [InlineData("bia.com")]
  [InlineData("ana@exemplo")]
  [InlineData("ana souza@exemplo.com ")]
  [InlineData("ana@@exemplo.com ")]
  public void RecusaEmailInvalido(string? email)
  => Assert.Equal("informe um e-mail válido", TicketService.Validate(new TicketRequest(email!, "tem app?")));

  [Theory]
  [InlineData(500, true)]
  [InlineData(501, false)]
  public void LimitaOTamanhoDaPergunta(int tamanho, bool aceita)
  => Assert.Equal(aceita, TicketService.Validate(new 
  TicketRequest("ana@exemplo.com", new string('a', tamanho))) is null);

  [Theory]
  [InlineData(10, true)]
  [InlineData(11, false)]
  public void LimitaOHistorico(int trocas, bool aceita)
  {
    var history = Enumerable.Repeat(new ChatTurn("e pix?", "Sim."), trocas).ToList();

    Assert.Equal(aceita, TicketService.Validate(new
    TicketRequest("ana@exemplo.com", "tem app?", history)) is null);
  }
   
}