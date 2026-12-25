# Suporte IA — chatbot de atendimento com RAG

[English](README.md) | **Português**

[![testes](https://github.com/patrick2m/suporte-ia/actions/workflows/testes.yml/badge.svg)](https://github.com/patrick2m/suporte-ia/actions/workflows/testes.yml)

Chatbot de suporte da **Fluxa**, uma startup fictícia de gestão de tarefas. Ele responde com base na documentação da empresa, mostra de onde tirou cada resposta e admite quando não sabe.

O mesmo RAG foi implementado em **C#**, **Python**, **Node.js (TypeScript)** e **Go**, com o mesmo contrato HTTP, e os quatro são avaliados com as mesmas 30 perguntas. A IA roda **100% local**, com Ollama.

![Chat respondendo com a fonte](docs/prints/chat.png)

## Como funciona

```mermaid
flowchart LR
  P[Pergunta] --> W[Reescrita, se houver histórico]
  W --> E[Embedding]
  E --> B[(PostgreSQL + pgvector)]
  B --> T[4 trechos mais próximos]
  T --> L[LLM]
  L --> R[Resposta + fontes]
```

## Stack

| Camada | Tecnologia                                                    |
|--------|---------------------------------------------------------------|
| Front  | React, TypeScript, Vite                                       |
| API 1  | .NET 10, minimal API, EF Core                                 |
| API 2  | Python, FastAPI, psycopg                                      |
| API 3  | Node.js, TypeScript, Express, Zod                             |
| API 4  | Go, net/http, pgx                                             |
| Banco  | PostgreSQL 17 + pgvector                                      |
|   IA   | Ollama: `nomic-embed-text` (embeddings) e `gemma4:e4b` (chat) |
| Infra  | Docker Compose                                                |

## Como rodar

Precisa de [Docker](https://www.docker.com/) e [Ollama](https://ollama.com/). Testado no Windows 11 com Docker Desktop.

```
ollama pull nomic-embed-text
ollama pull gemma4:e4b
docker compose up -d --build
curl -X POST -d "" http://localhost:5269/ingest
```

Abra http://localhost:5173. Portas das APIs: .NET 5269, Python 8000, Node 3000 e Go 4000.

Para o front usar a API Python, defina `VITE_API_URL=http://localhost:8000` e reconstrua com 
`docker compose up -d --build frontend`.

## Avaliação

São 30 perguntas: 22 com resposta na documentação e 8 fora do assunto.

|        | Busca | Resposta | Imagem Docker |
|--------|-------|----------|---------------|
|  .NET  | 21/22 |  28/30   |    353 MB     |
| Python | 21/22 |  29/30   |    244 MB     |
|  Node  | 21/22 |  29/30   |    269 MB     |
|   Go   | 21/22 |  29/30   |     23 MB     |

A diferença nas respostas vem de quebras de linha no prompt e está na margem de ruído.

Há também 20 conversas curtas, em que a última pergunta depende das anteriores ("e o Empresa?"):

|        | Antes do histórico | Com histórico |
|--------|--------------------|---------------|
|  .NET  |        9/20        |     20/20     |
| Python |          -         |     20/20     |
|  Node  |          -         |     20/20     |
|   Go   |          -         |     20/20     |

Parte dessas conversas foi usada para ajustar o prompt, então o 20/20 serve para detectar regressões, e não como garantia.

```bash
python eval/avaliar.py                                       # .NET
python eval/avaliar.py http://127.0.0.1:8000                 # Python
python eval/avaliar.py http://127.0.0.1:3000                 # Node
python eval/avaliar.py http://127.0.0.1:4000                 # Go
python eval/avaliar.py http://127.0.0.1:5269 conversas.json  # conversas
```

## Testes

A avaliação mede a IA; os testes conferem o código. Os rápidos usam busca e IA falsas ou só código puro, e rodam no GitHub a cada push:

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

O teste da busca confere se cada pergunta traz a seção certa nas quatro APIs. Ele precisa dos containers e do Ollama no ar, por isso roda só localmente, a partir da raiz:

```bash
python -m pytest eval
```

## Decisões

- **Chunking por seção:** cada `##` vira um trecho, com o título junto para manter o contexto.
- **Ingestão idempotente:** um hash evita reprocessar documentos que não mudaram.
- **Resposta em JSON com os trechos usados:** as fontes exibidas são as que o modelo citou, e não tudo o que a busca trouxe.
- **4 trechos, e não 8:** com 8, a busca acertou 22/22, mas a resposta piorou por excesso de contexto.
- **`gemma4:e4b` em vez de `gemma3:4b`:** os dois acertaram 28/30, mas o `gemma3` afirmava coisas falsas, como SSO em um plano que não tem.
- **Streaming com SSE:** o texto aparece enquanto é gerado. O modelo responde em JSON, então a API "fecha" o JSON parcial a cada pedaço para extrair o texto.
- **Histórico com reescrita da pergunta:** o front envia as últimas 3 trocas, e o modelo reescreve a pergunta para que ela faça sentido sozinha antes da busca. A API continua sem estado, e a resposta final usa só a documentação, nunca a conversa.
- **Falar com um atendente:** quando o bot não encontra a resposta, a tela oferece abrir um chamado com o e-mail, a pergunta e as últimas trocas da conversa. A tabela é criada pela migração do .NET, e os quatro backends gravam nela.

## Limitações conhecidas

- "Posso pagar com boleto no plano Time?": a busca não traz o trecho certo. Testei busca híbrida (vetor + palavra-chave) com 5 trechos: a busca foi a 22/22, mas a resposta caiu de 29 para 27 em 30, então mantive só o vetor.
- "Qual o telefone do suporte?": a API .NET responde sobre o suporte prioritário, em vez de dizer que não encontrou.
- Sem autenticação, e por isso não há endpoint para listar os chamados, que têm e-mail de clientes: eles são lidos direto no banco. O histórico fica só na memória do navegador e se perde ao recarregar a página.
