# Suporte IA — chatbot de atendimento com RAG

Chatbot de suporte para uma startup SaaS fictícia (a **Fluxa**, um app de gestão de tarefas para times pequenos).
Ele responde dúvidas de clientes **com base na documentação da empresa** e mostra de onde tirou cada resposta.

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
