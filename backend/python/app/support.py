import logging
import time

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

class SupportService:
  def __init__(self, search: SearchService, chat: ChatService) -> None:
    self._search = search
    self._chat = chat

  def answer(self, question: str) -> dict:
    start = time.perf_counter()
    chunks = self._search.search(question, top=4)

    context = "\n\n".join(f"[{i}] {c['content']}" for i, c in enumerate(chunks, start=1))
    user_prompt = f"Trechos da documentação:\n\n{context}\n\nPergunta do cliente: {question}"

    reply = self._chat.complete(SYSTEM_PROMPT, user_prompt, REPLY_SCHEMA)

    numbers = [n for n in dict.fromkeys(reply["trechos"]) if 1 <= n <= len(chunks)]
    sources = [{"source": chunks[n-1]["source"], "section": chunks[n-1]["section"]} for n in numbers]

    logger.info("chat em %.0f ms, %d fontes", (time.perf_counter() - start) * 1000, len(sources))

    if not sources or not reply["resposta"].strip():
      logger.warning("Pergunta sem resposta: %s", question)
      return {"answer": NOT_FOUND, "sources": []}

    return {"answer": reply["resposta"], "sources": sources}