import json
import sys
from pathlib import Path
from urllib.parse import urlencode
from urllib.request import Request, urlopen

API_URL = sys.argv[1] if len(sys.argv) > 1 else "http://localhost:5269"
ARQUIVO = sys.argv[2] if len(sys.argv) > 2 else "perguntas.json"
RECUSA = "Não encontrei essa informação"

def chamar(caminho, corpo=None):
  dados = json.dumps(corpo).encode() if corpo else None
  req = Request(API_URL + caminho, dados, {"Content-Type": "application/json"})
  with urlopen(req, timeout=300) as resposta:
    return json.load(resposta)

def conversar(caso):
  historico = []
  for pergunta in caso.get("historico", []):
    resposta = chamar("/chat", {"question": pergunta, "history": historico})
    historico.append({"question": pergunta, "answer": resposta["answer"]})
  return chamar("/chat", {"question": caso["pergunta"], "history": historico})

def buscou_certo(caso, fontes):
  if "historico" in caso:
    return caso["secao"] in [f["section"] for f in fontes]
  trechos = chamar("/search?" + urlencode({"q": caso["pergunta"]}))
  return caso["secao"] in [t["section"] for t in trechos]


def respondeu_certo(caso, resposta):
  recusou = RECUSA in resposta
  if caso["secao"] is None:
    return recusou
  texto = resposta.lower()
  tem_esperado = all(e.lower() in texto for e in caso["esperado"])
  tem_proibido = any(p.lower() in texto for p in caso.get("proibido", []))
  return not recusou and tem_esperado and not tem_proibido

sys.stdout.reconfigure(encoding="utf-8")
casos = json.loads((Path(__file__).parent / ARQUIVO).read_text(encoding="utf-8"))
com_resposta = [c for c in casos if c["secao"]]
buscas = respostas = 0

for caso in casos:
  retorno = conversar(caso)
  resposta = retorno["answer"]
  busca_ok = buscou_certo(caso, retorno["sources"]) if caso["secao"] else None
  resposta_ok = respondeu_certo(caso, resposta)
  buscas += busca_ok is True
  respostas += resposta_ok

  if busca_ok is False or not resposta_ok:
    print(f"FALHOU: {caso['pergunta']}")
    print(f" busca: {'ok' if busca_ok else 'não achou' if busca_ok is False else '-'}")
    print(f"  resposta: {resposta}\n")

print(f"Busca:    {buscas}/{len(com_resposta)}")
print(f"Resposta: {respostas}/{len(casos)}")