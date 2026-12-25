# Suporte IA: a support chatbot with RAG

**English** | [Português](README.pt-BR.md)

[![tests](https://github.com/patrick2m/suporte-ia/actions/workflows/testes.yml/badge.svg)](https://github.com/patrick2m/suporte-ia/actions/workflows/testes.yml)

A support chatbot for **Fluxa**, a fictional task management startup. It answers from the company's documentation, shows where each answer came from, and says so when it doesn't know.

The same RAG backend is implemented in **C#**, **Python**, **Node.js (TypeScript)** and **Go**. All four share the same HTTP contract and are evaluated with the same 30 questions. The AI runs **100% locally** with Ollama, with no paid APIs.

![Chat answering with its sources](docs/prints/chat.png)

The product serves Brazilian customers, so the chat and the documentation are in Portuguese. In the screenshot:

| Customer | Chatbot |
|----------|---------|
| How much is the Team plan? | R$ 29 per person per month, or R$ 24 on the annual plan. *(source: Pricing › Team)* |
| Does the Team plan have SSO login? | SSO is available on the Enterprise plan. *(source: Pricing › Enterprise)* |
| What is the capital of France? | I couldn't find that in the documentation. |

## How it works

```mermaid
flowchart LR
  P[Question] --> W[Rewrite, if there is history]
  W --> E[Embedding]
  E --> B[(PostgreSQL + pgvector)]
  B --> T[4 closest chunks]
  T --> L[LLM]
  L --> R[Answer + sources]
```

## Stack

| Layer    | Technology                                                     |
|----------|----------------------------------------------------------------|
| Frontend | React, TypeScript, Vite                                        |
| API 1    | .NET 10, minimal API, EF Core                                  |
| API 2    | Python, FastAPI, psycopg                                       |
| API 3    | Node.js, TypeScript, Express, Zod                              |
| API 4    | Go, net/http, pgx                                              |
| Database | PostgreSQL 17 + pgvector                                       |
| AI       | Ollama: `nomic-embed-text` (embeddings) and `gemma4:e4b` (chat) |
| Infra    | Docker Compose, GitHub Actions                                 |

## Getting started

You need [Docker](https://www.docker.com/) and [Ollama](https://ollama.com/). Tested on Windows 11 with Docker Desktop.

```bash
ollama pull nomic-embed-text
ollama pull gemma4:e4b
docker compose up -d --build
curl -X POST -d "" http://localhost:5269/ingest
```

In Windows PowerShell, use `curl.exe` instead of `curl`.

Open http://localhost:5173. API ports: .NET 5269, Python 8000, Node 3000 and Go 4000.

The frontend uses the .NET API by default. To switch to another one, set `VITE_API_URL` (for example, `http://localhost:4000` for Go) and rebuild with `docker compose up -d --build frontend`.

## Evaluation

There are 30 questions: 22 answered by the documentation and 8 off-topic, which the bot should decline.

|        | Search | Answer | Docker image |
|--------|--------|--------|--------------|
| .NET   | 21/22  | 28/30  | 353 MB       |
| Python | 21/22  | 29/30  | 244 MB       |
| Node   | 21/22  | 29/30  | 269 MB       |
| Go     | 21/22  | 29/30  | 23 MB        |

The gap in the answers comes from line breaks in the prompt and is within the noise margin.

There are also 20 short conversations where the last question depends on the previous ones ("and the Enterprise one?"):

|        | Before history | With history |
|--------|----------------|--------------|
| .NET   | 9/20           | 20/20        |
| Python | -              | 20/20        |
| Node   | -              | 20/20        |
| Go     | -              | 20/20        |

Some of these conversations were used to tune the prompt, so 20/20 is a regression check, not a guarantee.

```bash
python eval/avaliar.py                                       # .NET
python eval/avaliar.py http://127.0.0.1:8000                 # Python
python eval/avaliar.py http://127.0.0.1:3000                 # Node
python eval/avaliar.py http://127.0.0.1:4000                 # Go
python eval/avaliar.py http://127.0.0.1:5269 conversas.json  # conversations
```

## Tests

The evaluation measures the AI; the tests check the code. The fast ones use a fake search and a fake AI, or pure code only, and run on GitHub on every push:

```bash
dotnet test backend/dotnet-tests

cd backend/python
pip install -r requirements-dev.txt
python -m pytest
cd ../node
npm ci
npm test
cd ../go
go test ./...
```

The search test checks that each question finds the right section in all four APIs. It needs the containers and Ollama running, so it only runs locally, from the repository root:

```bash
python -m pytest eval
```

## Design decisions

- **Chunking by section:** each `##` becomes one chunk, and keeps the document title for context.
- **Idempotent ingestion:** a hash avoids reprocessing documents that haven't changed.
- **JSON answers that list the chunks used:** the sources shown are the ones the model cited, not everything the search returned.
- **4 chunks instead of 8:** with 8, search reached 22/22, but the answers got worse because of the extra context.
- **`gemma4:e4b` over `gemma3:4b`:** both scored 28/30, but `gemma3` stated false things, such as SSO on a plan that doesn't have it.
- **Streaming with SSE:** the text appears as it is generated. The model answers in JSON, so the API "closes" the partial JSON on every piece to extract the text.
- **History through question rewriting:** the frontend sends the last 3 exchanges, and the model rewrites the question so it makes sense on its own before the search. The API stays stateless, and the final answer uses only the documentation, never the conversation.
- **Talk to a human:** when the bot can't find an answer, the UI offers to open a ticket with the customer's email, the question and the last exchanges. The table is created by the .NET migration, and all four backends write to it.

## Known limitations

- "Can I pay by boleto (bank slip) on the Team plan?": the search misses the right chunk. I tried hybrid search (vector + keyword) with 5 chunks: search went up to 22/22, but answers dropped from 29 to 27 out of 30, so I kept vector search only.
- "What is the support phone number?": the .NET API talks about priority support instead of saying it couldn't find the answer.
- There is no authentication, so there is no endpoint to list tickets, which contain customer emails: they are read directly from the database. The chat history lives only in browser memory and is lost on page reload.
