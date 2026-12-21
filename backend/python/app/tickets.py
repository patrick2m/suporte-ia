import logging
import re

from psycopg.types.json import Jsonb
from psycopg_pool import ConnectionPool

logger = logging.getLogger("uvicorn.error")

EMAIL = re.compile(r"^[^@\s]+@[^@\s]+\.[^@\s]+$")

INSERT_SQL = """
  INSERT INTO "Tickets" ("Email", "Question", "Conversation")
  VALUES (%(email)s, %(question)s, %(conversation)s)
  RETURNING "Id"
"""

def validate_ticket(email: str, question: str, history: list[dict]) -> str | None:
  if len(email) > 200 or not EMAIL.match(email.strip()):
    return "informe um e-mail válido"
  if not question.strip() or len(question) > 500:
    return "a pergunta deve ter até 500 caracteres"
  if len(history) > 10 or any(len(t["question"]) > 500 or len(t["answer"]) > 2000 for t in history):
    return "histórico grande demais"
  return None

class TicketService:
  def __init__(self, pool: ConnectionPool) -> None:
    self._pool = pool

  def create(self, email: str, question: str, history: list[dict]) -> int:
    with self._pool.connection() as conn:
      row = conn.execute(INSERT_SQL, {"email": email, "question": question, "conversation": Jsonb(history)}).fetchone()

    logger.info("Chamado %d aberto: %s", row[0], question)
    return row[0]