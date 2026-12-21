import json

import pytest

from app.support import NOT_FOUND, SupportService, parse_partial

@pytest.mark.parametrize("texto, resposta", [
  (r'{"trechos": [1, 2], "resposta": "Custa R$ 29 por mês."}', "Custa R$ 29 por mês."),
  (r'{"trechos":[1],"resposta": "Clique em \"Salvar\".\nPronto."}', 'Clique em "Salvar".\nPronto.'),
  (r'{"trechos":[1],"resposta":"Voc\u00ea pode."}', "Você pode."),
  (r'{"trechos":[1],"resposta":"Pronto \ud83d\ude00!"}', "Pronto 😀!"),
])
def teste_funciona_cortando_o_json_em_qualquer_ponto(texto, resposta):
  anterior = ""

  for corte in range(len(texto) + 1):
    parcial = (parse_partial(texto[:corte]) or {"resposta": ""})["resposta"]
    assert parcial.startswith(anterior)
    assert resposta.startswith(parcial)
    anterior = parcial

  anterior = parcial

  assert anterior == resposta

class FakeSearch:
  def search(self, question, top):
    self.question = question
    return [
      {"source": "planos.md", "section": "Time", "content": "R$ 29"},
      {"source": "planos.md", "section": "Empresa", "content": "R$ 59"},
    ]

class FakeChat:
  def __init__(self, trechos, resposta):
    self.reply = {"trechos": trechos, "resposta": resposta}

  def complete(self, system_prompt, user_prompt, schema):
    if "pergunta" in schema["properties"]:
      return {"pergunta": "Quanto custa o plano Empresa?"}
    return self.reply

  def stream(self, system_prompt, user_prompt, schema):
    yield from json.dumps(self.reply)

def juntar(eventos):
  eventos = list(eventos)
  return {"answer": "".join(e.get("text", "") for e in eventos), "sources": eventos[-1]["sources"]}

@pytest.mark.parametrize("trechos, resposta, esperado", [
  ([2], "Custa R$ 59.", {"answer": "Custa R$ 59.", "sources": [{"source": "planos.md", "section": "Empresa"}]}),
  ([2, 2, 9], "Custa R$ 59.", {"answer": "Custa R$ 59.", "sources": [{"source": "planos.md", "section": "Empresa"}]}),
  ([], "O telefone é 0800.", {"answer": NOT_FOUND, "sources": []}),
  ([1], "", {"answer": NOT_FOUND, "sources": []}),
])
def test_chat_e_streaming_dao_a_mesma_resposta(trechos, resposta, esperado):
  service = SupportService(FakeSearch(), FakeChat(trechos, resposta))

  assert service.answer("quanto custa?", []) == esperado
  assert juntar(service.stream("quanto custa?", [])) == esperado

def test_so_reescreve_a_pergunta_quando_ha_historico():
  search = FakeSearch()
  service = SupportService(search, FakeChat([2], "Custa R$ 59."))

  service.answer("e o Empresa?", [])
  assert search.question == "e o Empresa?"

  service.answer("e o Empresa?", [{"question": "Quanto custa o plano Time?", "answer": "R$ 29."}])
  assert search.question == "Quanto custa o plano Empresa?"