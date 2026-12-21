import pytest

from app.tickets import validate_ticket

@pytest.mark.parametrize("email", [
  "ana@exemplo.com",
  " ana@exemplo.com ",
  "ana.souza+fluxa@mail.exemplo.com.br",
])
def test_aceita_email_valido(email):
  assert validate_ticket(email, "tem app?", []) is None

@pytest.mark.parametrize("email", ["", "bia.com", "ana@exemplo", "ana souza@exemplo.com", "ana@@exemplo.com"])
def test_recusa_email_invalido(email):
  assert validate_ticket(email, "tem app?", []) == "informe um e-mail válido"

@pytest.mark.parametrize("tamanho, aceita", [(500, True), (501, False)])
def test_limita_a_pergunta(tamanho, aceita):
  assert (validate_ticket("ana@exemplo.com", "a" * tamanho, []) is None) == aceita

@pytest.mark.parametrize("trocas, aceita", [(10, True), (11, False)])
def test_limita_o_historico(trocas, aceita):
  history = [{"question": "e pix?", "answer": "Sim."}] * trocas
  assert (validate_ticket("ana@exemplo.com", "tem app?", history) is None) == aceita