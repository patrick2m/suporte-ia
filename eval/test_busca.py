import json
from pathlib import Path
from urllib.parse import urlencode
from urllib.request import urlopen

import pytest

APIS = {
  "dotnet": "http://127.0.0.1:5269", 
  "python": "http://127.0.0.1:8000", 
  "node": "http://127.0.0.1:3000",
  "go": "http://127.0.0.1:4000"
}
CASOS = json.loads((Path(__file__).parent / "perguntas.json").read_text(encoding="utf-8"))

def parametro(caso):
  falha = pytest.mark.xfail(reason="falha conhecida", raises=AssertionError, strict=True)
  marcas = [falha] if caso.get("falha_conhecida") else []
  return pytest.param(caso["pergunta"], caso["secao"], id=caso["pergunta"], marks=marcas)

@pytest.mark.parametrize("api", APIS)
@pytest.mark.parametrize("pergunta, secao", [parametro(c) for c in CASOS if c["secao"]])
def test_a_busca_traz_a_secao_certa(api, pergunta, secao):
  with urlopen(f"{APIS[api]}/search?{urlencode({'q': pergunta})}", timeout=60) as resposta:
    trechos = json.load(resposta)

  assert secao in [t["section"] for t in trechos]