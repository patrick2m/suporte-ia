import logging

from psycopg.types.json import Jsonb
from psycopg_pool import ConnectionPool

logger = logging.getLogger("uvicorn.error")

INSERT_SQL = """
  INSERT INTO "Tickets" ("Email", "Question", "Conversation")
  VALUES (%(email)s, %(question)s, %(conversation)s)
  RETURNING "Id"
"""

class TicketService:
  def __init__(self, pool: ConnectionPool) -> None:
    self._pool = pool

  def create(self, email: str, question: str, history: list[dict]) -> int:
    with self._pool.connection() as conn:
      row = conn.execute(INSERT_SQL, {"email": email, "question": question, "conversation": Jsonb(history)}).fetchone()

    logger.info("Chamado %d aberto: %s", row[0], question)
    return row[0]