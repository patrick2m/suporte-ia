# Roadmap

Marque cada passo quando terminar (e faça o commit).

- [x] **Passo 0 — Ambiente:** ferramentas, Git, PostgreSQL com pgvector no Docker
- [x] **Passo 1 — API e banco:** projeto .NET, conexão com o Postgres, tabela de trechos (EF Core)
- [x] **Passo 2 — Ingestão:** ler os `.md` da `knowledge-base/`, dividir em trechos (chunking) e salvar
- [x] **Passo 3 — Embeddings:** escolher o provedor, transformar cada trecho em vetor e guardar no pgvector
- [x] **Passo 4 — Busca semântica:** endpoint que recebe uma pergunta e devolve os trechos mais parecidos
- [x] **Passo 5 — Resposta com LLM:** montar o prompt, chamar o modelo, devolver resposta + fontes
- [x] **Passo 6 — Front React:** tela de chat que consome a API
- [x] **Passo 7 — Qualidade:** perguntas de teste, tratar "não sei", logs, limites de custo
- [x] **Passo extra — Backend em Python:** mesmo contrato `POST /chat` com FastAPI, avaliado com as mesmas perguntas
- [x] **Passo 8 — Entrega:** Docker Compose completo, README com prints, publicar no GitHub

## Extras (depois do básico)

- [x] Streaming da resposta (texto aparecendo aos poucos)
- [x] Histórico da conversa
- [x] Botão "falar com humano" quando o bot não souber responder
- [x] Testes automatizados da busca (a pergunta X deve trazer o documento Y)

## Backend em Node (TypeScript)

- [x] **Node 1 — Base:** projeto, configuração, conexão com o banco e `GET /health`
- [x] **Node 2 — Busca:** embedding no Ollama e `GET /search`
- [x] **Node 3 — Chat:** `POST /chat` com validação e fontes
- [x] **Node 4 — Streaming e histórico:** `POST /chat/stream` e reescrita da pergunta
- [x] **Node 5 — Chamados:** `POST /tickets`
- [x] **Node 6 — Testes e entrega:** testes, CI, Docker, avaliação e README

## Backend em Go

- [ ] **Go 1 — Base:** módulo, configuração, conexão com o banco e `GET /health`
- [ ] **Go 2 — Busca:** embedding no Ollama e `GET /search`
- [ ] **Go 3 — Chat:** `POST /chat` com validação e fontes
- [ ] **Go 4 — Streaming e histórico:** `POST /chat/stream` e reescrita da pergunta
- [ ] **Go 5 — Chamados:** `POST /tickets`
- [ ] **Go 6 — Testes e entrega:** testes, CI, Docker, avaliação e README
