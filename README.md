# Suporte IA — chatbot de atendimento com RAG

Chatbot de suporte da **Fluxa**, uma startup ficticia de gestãode tarefas. ele responde com base na documentação da empresa, mostra de onde tirou cada resposta e admite quando não sabe.

O mesmo RAG foi implementado em **C#** e em **Python**, com o mesmo contrato HTTP, e os dois são avaliados com as mesmas 30 perguntas. A IA roda **100% local**, com Ollama.

![Chat respondendo com a fonte](docs/prints/chat.png)

## Como funciona

```mermaid
flowchart LR
  P[Pergunta] --> E[Embedding]
  E --> B[(PostgreSQL + pgvector)]
  B --> T[4 trechos mais próximos]
  T --> L[LLM]
  L --> R[Resposta + fontes]
```

## Stack

| Camada | Tecnologia
|---|---|
| Front | React, Typescript, Vite |
| API 1 | .NET 10, minimal API, EF Core |
| API 2 | Python, FastAPI, psycopg |
| Banco | PostgreSQL 17 + pgvector |
| IA | Ollama: `nomic-embed-text` (embeddings) e `gemma4:e4b` (chat) |
| Infra | Docker Compose |

## Como rodar

Precisa de [Docker](http://www.docker.com/) e [Ollama](https://ollama.com/). Testado no Windows 11 com Docker Desktop.

```
ollama pull nomic-embed-text
ollama pull gemma4:e4b
docker compose up -d --build
curl -X POST -d "" http://localhost:5269/ingest
```

Abra http://localhost:5173. A API .NET usa a porta 5269 e a Python, a 8000.

Para o front usar a API Python, defina `VITE_API_URL=http://localhost:8000` e reconstrua com 
`docker compose up -d --build frontend`.

## Avaliação

São 30 perguntas: 22 com resposta na documentação e 8 fora do assunto.

|        | Busca | Resposta  |
|--------|-------|-----------|
|  .NET  | 21/22 |   28/30   |
| Python | 21/22 |   29/30   |

A diferença vem de quebras de linha no prompt e está na margem de ruído.

```bash
python eval/avaliar.py                        # .NET
python eval/avaliar.py http://127.0.0.1:8000  # Python
```

## Decisões

- **Chunking por seção:** cada `##` vira um trecho, com o título junto para manter o contexto.
- **Ingestão idempotente:** um hash evita reprocessar documentos que não mudaram.
- **Resposta em JSON com os trechos usados:** as fontes exibidas são as que o modelo citou, e não tudo o que a busca trouxe.
- **4 trecho, e não 8:** com 8, a busca acertou 22/22, mas a resposta pioroupor excesso de contexto.
- **`gemma4:e4b` em vez de `gemma3:4b`:** os dois acertaram 28/30, mas o `gemma3` afirmava coisas falsas, como SSO em um plano que não tem.

## Limitações conhecid

- "Posso pagar com boleto no plano Time?": a busca não traz o trecho certo. O próximo passo seria a busca híbrida (vetor + palavra-chave).
- "Qual o telefone do suporte?": a API .NET responde sobre o suporte prioritário, em vez de dizer que não encontrou.
- Sem autenticação e sem histórico de conversa.

> Projeto de estudo: o objetivo é aprender na prática como integrar um LLM a uma aplicação real,
> usando a mesma stack do dia a dia (.NET + React).

## O que é RAG, em uma frase

Em vez de perguntar direto ao modelo, a aplicação **primeiro busca** os trechos da documentação mais parecidos
com a pergunta e **depois pede ao modelo** que responda usando só esses trechos.

```
Pergunta ──► embedding ──► busca no PostgreSQL (pgvector) ──► trechos relevantes
                                                                   │
Resposta + fontes ◄── LLM ◄── prompt = instruções + trechos + pergunta
```

## Stack

| Camada | Tecnologia |
|---|---|
| API | .NET (C#), ASP.NET Core Web API, Entity Framework Core |
| Banco | PostgreSQL + extensão pgvector (via Docker) |
| Front | React + TypeScript (Vite) |
| IA | API de embeddings + API de LLM (provedor definido no passo 3) |
| Infra | Docker Compose |

## Estrutura

```
suporte-ia/
├── backend/          API .NET (você cria no passo 1)
├── frontend/         React + TS (você cria no passo 6)
├── knowledge-base/   documentos da Fluxa que o bot vai "ler"
├── docs/             guias passo a passo
├── docker-compose.yml
└── ROADMAP.md        checklist do projeto
```

## Como usar este repositório

1. Siga os guias em `docs/` na ordem. Cada um explica **o que** você vai fazer e **por que**.
2. **Digite o código à mão**, mesmo que esteja no guia. Quando algo der erro, é aí que se aprende.
3. Faça um commit ao fim de cada passo, com uma mensagem que diga o que você aprendeu ou construiu.
4. Marque o passo no `ROADMAP.md`.

Comece por [`docs/passo-00-ambiente.md`](docs/passo-00-ambiente.md).
