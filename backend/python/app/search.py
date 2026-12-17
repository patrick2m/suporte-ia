from pgvector import Vector
from psycopg.rows import dict_row
from psycopg_pool import ConnectionPool

from app.ai import EmbeddingService

SEARCH_SQL = """
  SELECT "Source" AS source, "Section" AS section, "Content" AS content, 
    "Embedding" <=> %(vector)s AS distance
  FROM "Chunks"
  WHERE "Embedding" IS NOT NULL
  ORDER BY distance
  LIMIT %(top)s
"""

class SearchService:
  def __init__(self, pool: ConnectionPool, embeddings: EmbeddingService) -> None:
    self._pool = pool
    self._embeddings = embeddings

  def search(self, question: str, top: int) -> list[dict]:
    vector = Vector(self._embeddings.embed_query(question))

    with self._pool.connection() as conn, conn.cursor(row_factory=dict_row) as cursor:
      return cursor.execute(SEARCH_SQL, {"vector": vector, "top": top}).fetchall()