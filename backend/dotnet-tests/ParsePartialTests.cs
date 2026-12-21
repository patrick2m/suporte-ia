using SuporteIa.Api.Chat;

namespace SuporteIa.Api.Tests;

public class ParsePartialTests
{
  [Theory]
  [InlineData("""{"trechos": [1, 2], "resposta": "Custa R$ 29 por mês."}""", "Custa R$ 29 por mês.")]
  [InlineData("""{"trechos":[1],"resposta": "Clique em \"Salvar\".\nPronto."}""", "Clique em \"Salvar\".\nPronto.")]
  [InlineData("""{"trechos":[1],"resposta": "Voc\u00ea pode."}""", "Você pode.")]
  [InlineData("""{"trechos":[1],"resposta":"Pronto \ud83d\ude00!"}""", "Pronto 😀!")]
  public void FuncionaCortandoOJsonEmQualquerPonto(string json, string resposta)
  {
    var anterior = "";

    for (var corte = 0; corte <= json.Length; corte++)
    {
      var parcial = SupportService.ParsePartial(json[..corte])?.Resposta ?? "";

      Assert.StartsWith(anterior, parcial, StringComparison.Ordinal);
      Assert.StartsWith(parcial, resposta, StringComparison.Ordinal);
      anterior = parcial;
    }

    Assert.Equal(resposta, anterior);
  }

  [Theory]
  [InlineData("")]
  [InlineData("""{"trechos": [1, 2""")]
  [InlineData("""{"trechos": [1, 2], "resposta":""")]
  public void EsperaAteARespostaComecar(string json) => Assert.Null(SupportService.ParsePartial(json));
}