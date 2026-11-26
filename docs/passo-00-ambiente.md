# Passo 0 — Ambiente

**Objetivo:** deixar tudo pronto para programar e ter o banco de dados rodando.
**Tempo estimado:** 30 a 60 minutos.

## 0.1 Ferramentas

Confira no terminal o que você já tem:

```bash
dotnet --version     # SDK do .NET. Use a versão LTS mais recente
node --version       # Node.js (para o front, passo 6)
git --version
docker --version
docker compose version
```

Se algo faltar:
- .NET SDK: https://dotnet.microsoft.com/download
- Node.js (LTS): https://nodejs.org
- Docker Desktop: https://www.docker.com/products/docker-desktop
- Git: https://git-scm.com

Editor: Visual Studio, Rider ou VS Code, o que você preferir.

## 0.2 Repositório Git

Dentro da pasta `suporte-ia`:

```bash
git init
git add .
git commit -m "chore: esqueleto inicial do projeto"
```

Crie um repositório **vazio** no GitHub (sem README) chamado `suporte-ia` e conecte:

```bash
git branch -M main
git remote add origin https://github.com/patrick2m/suporte-ia.git
git push -u origin main
```

> Atenção: o `.gitignore` já ignora `.env` e `appsettings.Development.json`.
> Nunca suba chaves de API para o GitHub.

## 0.3 Subir o PostgreSQL com pgvector

Abra o `docker-compose.yml` e leia. Entenda cada linha antes de rodar:

- `image: pgvector/pgvector:pg17` é o PostgreSQL já com a extensão **pgvector**, que guarda vetores e busca por similaridade.
- `ports: "5432:5432"` expõe o banco na sua máquina.
- `volumes` guarda os dados mesmo se você apagar o container.

Suba o banco:

```bash
docker compose up -d
docker compose ps
```

O serviço `db` deve aparecer como `running`.

## 0.4 Testar a extensão

Entre no banco e ative o pgvector:

```bash
docker exec -it suporte-ia-db psql -U suporte -d suporte_ia
```

Dentro do `psql`:

```sql
CREATE EXTENSION IF NOT EXISTS vector;
SELECT '[1,2,3]'::vector <-> '[1,2,4]'::vector AS distancia;
\q
```

Se retornou `1`, o banco calculou a distância entre dois vetores. É exatamente isso que faremos
com os textos nos próximos passos, só que com vetores bem maiores.

## Checklist do passo

- [ ] `dotnet`, `node`, `git` e `docker` funcionando
- [ ] Repositório no GitHub com o primeiro commit
- [ ] Banco rodando e `distancia = 1` no teste

## Para pensar (vai ajudar em entrevistas)

1. Por que usar um banco relacional com extensão de vetores em vez de um banco vetorial dedicado?
2. O que significa "distância" entre dois textos?

Próximo: [`passo-01-api-e-banco.md`](passo-01-api-e-banco.md)
