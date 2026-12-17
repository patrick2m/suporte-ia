from typing import Protocol
import httpx
from app.config import settings
import json
from collections.abc import Iterator

class EmbeddingService(Protocol):
  def embed_query(self, text: str) -> list[float]: ...

class ChatService(Protocol):
  def complete(self, system_prompt: str, user_prompt: str, schema: dict) -> dict: ...
  def stream(self, system_prompt: str, user_prompt: str, schema: dict) -> Iterator[str]: ...

class OllamaService:
  def __init__(self) -> None:
    self._http = httpx.Client(base_url=settings.ollama_base_url, timeout=300)

  def embed_query(self, text: str) -> list[float]:
    body = {"model": settings.embedding_model, "input": [f"search_query: {text}"], "keep_alive": "30m"}
    return self._post("/api/embed", body)["embeddings"][0]

  def complete(self, system_prompt: str, user_prompt: str, schema: dict) -> dict:
    body = self._chat_body(system_prompt, user_prompt, schema, stream=False)
    return json.loads(self._post("/api/chat", body)["message"]["content"])

  def stream(self, system_prompt: str, user_prompt: str, schema: dict) -> Iterator[str]:
    body = self._chat_body(system_prompt, user_prompt, schema, stream=True)
    with self._http.stream("POST", "/api/chat", json=body) as response:
      response.raise_for_status()
      for line in response.iter_lines():
        yield json.loads(line)["message"]["content"]

  def _chat_body(self, system_prompt: str, user_prompt: str, schema: dict, stream: bool) -> dict:
    return {
      "model": settings.chat_model,
      "stream": stream,
      "think": False,
      "keep_alive": "30m",
      "format": schema,
      "options": {"temperature": 0, "num_predict": 500},
      "messages": [
        {"role": "system", "content": system_prompt},
        {"role": "user", "content": user_prompt},
      ],
    }

  def _post(self, path: str, body: dict) -> dict:
    response = self._http.post(path, json=body)
    response.raise_for_status()
    return response.json()