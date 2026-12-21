import json
import logging
import re
import time
from collections.abc import Iterator

from app.ai import ChatService
from app.search import SearchService

logger = logging.getLogger("uvicorn.error")

NOT_FOUND = "Não encontrei essa informação na documentação."

SYSTEM_PROMPT = """Você é o assistente de suporte da Fluxa, um aplicativo de gestão de tarefas.

Regras:
- Responda somente com informações que estão nos trechos da documentação.
- Você pode tirar conclusões diretas do que está escrito. Se um trecho traz uma regra, um
limite ou uma permissão ligada à pergunta, aplique ao caso do cliente e explique.
- Nunca invente preços, prazos, limites ou funcionalidades.
- Responda em português do Brasil, de forma curta e direta.

Responda em JSON:
- "trechos": números dos trechos que respondem à pergunta. Lista vazia se nenhum trata do 
assunto.
- "resposta": a resposta ao cliente, baseada só nesses trechos. Texto vazio se a lista 
estiver vazia."""

REPLY_SCHEMA = {
  "type": "object",
  "properties": {
    "trechos": {"type": "array", "items": {"type": "integer"}},
    "resposta": {"type": "string"},
  },
  "required": ["trechos", "resposta"]
}

PARTIAL_JSON = re.compile(
    r'^\s*\{\s*"trechos"\s*:\s*\[[\d\s,]*\]\s*,\s*"resposta"\s*:\s*"(?:[^"\\]|\\u[dD][89abAB]..\\u.{4}|\\u(?![dD][89abAB]).{4}|\\[^u])*'
)

def parse_partial(text: str) -> dict | None:
  match = PARTIAL_JSON.match(text)
  return json.loads(match[0] + '"}') if match else None

def build_prompt(chunks: list[dict], question: str) -> str:
  context = "\n\n".join(f"[{i}] {c['content']}" for i, c in enumerate(chunks, start=1))
  return f"Trechos da documentação:\n\n{context}\n\nPergunta do cliente: {question}"

def build_sources(reply: dict, chunks: list[dict]) -> list[dict]:
  numbers = [n for n in dict.fromkeys(reply["trechos"]) if 1 <= n <= len(chunks)]
  return [{"source": chunks[n - 1]["source"], "section": chunks[n - 1]["section"]} for n in numbers]

REWRITE_PROMPT = """Você reescreve a última pergunta de um cliente para que ela faça sentido sozinha, sem a conversa.

Regras:
- Troque palavras como "ele", "isso" ou "e o outro" pelo assunto da pergunta mais recente.
- Se a última pergunta já faz sentido sozinha ou muda de assunto, devolva-a sem alterar nada.
- Não responda à pergunta e não acrescente informação.

Responda em JSON, com a pergunta reescrita em "pergunta"."""

REWRITE_SCHEMA = {
  "type": "object",
  "properties": {"pergunta": {"type": "string"}},
  "required": ["pergunta"]
}

class SupportService:
  def __init__(self, search: SearchService, chat: ChatService) -> None:
    self._search = search
    self._chat = chat

  def answer(self, question: str, history: list[dict]) -> dict:
    start = time.perf_counter()
    question = self._rewrite(question, history)
    chunks = self._search.search(question, top=4)

    reply = self._chat.complete(SYSTEM_PROMPT, build_prompt(chunks, question), REPLY_SCHEMA)
    sources = build_sources(reply, chunks)

    logger.info("chat em %.0f ms, %d fontes", (time.perf_counter() - start) * 1000, len(sources))

    if not sources or not reply["resposta"].strip():
      logger.warning("Pergunta sem resposta: %s", question)
      return {"answer": NOT_FOUND, "sources": []}

    return {"answer": reply["resposta"], "sources": sources}

  def stream(self, question: str, history: list[dict]) -> Iterator[dict]:
    question = self._rewrite(question, history)
    chunks = self._search.search(question, top=4)
    text = ""
    sent = 0
    sources = []

    for piece in self._chat.stream(SYSTEM_PROMPT, build_prompt(chunks, question), REPLY_SCHEMA):
      text += piece
      reply = parse_partial(text)
      if reply is None:
        continue

      sources = build_sources(reply, chunks)
      if not sources:
        break

      answer = reply["resposta"]
      if len(answer) > sent:
        yield {"text": answer[sent:]}
        sent = len(answer)

    if sent == 0:
      logger.warning("Pergunta sem resposta: %s", question)
      sources = []
      yield {"text": NOT_FOUND}

    yield {"sources": sources}

  def _rewrite(self, question: str, history: list[dict]) -> str:
    if not history:
      return question

    turns = "\n".join(f"Cliente: {t['question'][:500]}\nAssistente: {t['answer'][:500]}" for t in history[-3:])
    prompt = f"Conversa:\n{turns}\n\nÚltima pergunta: {question}"

    rewritten = self._chat.complete(REWRITE_PROMPT, prompt, REWRITE_SCHEMA)["pergunta"]
    logger.info("Pergunta reescrita: %s -> %s", question, rewritten)

    return rewritten.strip() or question