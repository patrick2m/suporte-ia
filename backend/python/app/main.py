import httpx
import json
import re
from fastapi import FastAPI, HTTPException, Request
from fastapi.middleware.cors import CORSMiddleware
from fastapi.responses import JSONResponse, StreamingResponse
from pgvector.psycopg import register_vector
from psycopg_pool import ConnectionPool
from pydantic import BaseModel
from itertools import chain

from app.ai import OllamaService
from app.config import settings
from app.search import SearchService
from app.support import SupportService
from app.tickets import TicketService

pool = ConnectionPool(settings.database_url, configure=register_vector, open=True)
ollama = OllamaService()
search_service = SearchService(pool, ollama)
support_service = SupportService(search_service, ollama)
ticket_service = TicketService(pool)

app = FastAPI(title="Suporte IA (Python)")

app.add_middleware(
  CORSMiddleware,
  allow_origins=[settings.frontend_origin],
  allow_methods=["*"],
  allow_headers=["*"]
)

@app.exception_handler(httpx.HTTPError)
def ollama_unavailable(request: Request, error: httpx.HTTPError):
  return JSONResponse({"detail": "serviço de IA indisponível"}, status_code=503)

@app.get("/health")
def health():
  with pool.connection() as conn:
    conn.execute("SELECT 1")
  return {"status": "ok"}

@app.get("/search")
def search(q: str, top: int = 4):
  if not q.strip():
    raise HTTPException(400, "informe a pergunta em q")
  return search_service.search(q, min(max(top, 1),10))

class ChatTurn(BaseModel):
  question: str
  answer: str

class ChatRequest(BaseModel):
  question: str
  history: list[ChatTurn] = []

def validate(question: str) -> None:
  if not question.strip():
    raise HTTPException(400, "informe a pergunta")
  if len(question) > 500:
    raise HTTPException(400, "a pergunta deve ter até 500 caracteres")

@app.post("/chat")
def chat(request: ChatRequest):
  validate(request.question)
  return support_service.answer(request.question, [t.model_dump() for t in request.history])

@app.post("/chat/stream")
def chat_stream(request: ChatRequest):
  validate(request.question)
  events = support_service.stream(request.question, [t.model_dump() for t in request.history])
  first = next(events)

  return StreamingResponse(
    (f"data: {json.dumps(event, ensure_ascii=False)}\n\n" for event in chain([first], events)),
    media_type="text/event-stream",
  )

EMAIL = re.compile(r"^[^@\s]+@[^@\s]+\.[^@\s]+$")

class TicketRequest(BaseModel):
  email: str
  question: str
  history: list[ChatTurn] = []

def validate_ticket(request: TicketRequest) -> None:
  if len(request.email) > 200 or not EMAIL.match(request.email.strip()):
    raise HTTPException(400, "informe um e-mail válido")
  if not request.question.strip() or len(request.question) > 500:
    raise HTTPException(400, "a pergunta deve ter até 500 caracteres")
  if len(request.history) > 10 or any(len(t.question) > 500 or len(t.answer) > 2000 for t in request.history):
    raise HTTPException(400, "histórico grande demais")

@app.post("/tickets", status_code=201)
def create_ticket(request: TicketRequest):
  validate_ticket(request)
  history = [t.model_dump() for t in request.history]
  return {"id": ticket_service.create(request.email.strip(), request.question.strip(), history)}