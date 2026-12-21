using System.Runtime.InteropServices;
using SuporteIa.Api.Ingestion;

namespace SuporteIa.Api.Tests;

public class MarkdownChunkerTests
{
  [Fact]
  public void CadaSecaoViraUmTrechoComOTituloJunto()
  {
    var chunks = MarkdownChunker.Split("# Planos\n\n## Time\nR$ 29\n\n## Empresa\nR$ 59");

    Assert.Equal(
      [new(0, "Time", "Planos > Time\n\nR$ 29"), new(1, "Empresa", "Planos > Empresa\n\nR$ 59")], chunks
    );
  }

  [Fact]
  public void TextoAntesDaPrimeiraSecaoUsaITitulo()
  {
    var chunk = Assert.Single(MarkdownChunker.Split("# Planos\n\nTemos três planos."));

    Assert.Equal(new(0, "Planos", "Planos\n\nTemos três planos."), chunk);
  }

  [Fact]
  public void SecaoVaziaNaoViraTrecho()
  {
    var chunk = Assert.Single(MarkdownChunker.Split("# Planos\n\n## Vazia\n\n## Time\nR$ 29"));

    Assert.Equal("Time", chunk.Section);
  }

  [Fact]
  public void QuebraDeLinhaDoWindowsDaOMesmoResultado()
  {
    const string markdown = "# Planos\n\n## Time\nR$ 29\n- 50 GB";

    Assert.Equal(MarkdownChunker.Split(markdown), MarkdownChunker.Split(markdown.Replace("\n", "\r\n")));
  }
}