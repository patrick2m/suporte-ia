# Passo 1 — API .NET e tabela de trechos

**Objetivo:** criar a API, conectar no PostgreSQL e criar a tabela que vai guardar os trechos da documentação.
**Você já conhece boa parte disso (C#, ASP.NET, EF Core)**. A novidade é só o pgvector, que entra no passo 3.

## 1.1 Criar o projeto

Na raiz do repositório:

```bash
cd backend
dotnet new webapi -n SuporteIa.Api --use-controllers false
cd SuporteIa.Api
```

Rode para ver funcionando:

```bash
dotnet run
```

Abra a URL que aparecer no terminal. Confira o endpoint de exemplo e pare com `Ctrl+C`.
Depois **apague** o endpoint de exemplo (`weatherforecast`) e o record `WeatherForecast` do `Program.cs`.

> O template muda um pouco entre versões do .NET. Se algo for diferente do que está aqui, leia o
> que o template gerou e adapte. Isso faz parte do aprendizado.

## 1.2 Pacotes

```bash
dotnet add package Npgsql.EntityFrameworkCore.PostgreSQL
dotnet add package Microsoft.EntityFrameworkCore.Design
```

Se o comando `dotnet ef` não existir na sua máquina:

```bash
dotnet tool install --global dotnet-ef
```

## 1.3 A entidade

Crie a pasta `Data` e dentro dela o arquivo `DocumentChunk.cs`:

```csharp
namespace SuporteIa.Api.Data;

public class DocumentChunk
{
    public int Id { get; set; }
    public string Source { get; set; } = "";   // nome do arquivo de origem
    public int Position { get; set; }          // ordem do trecho dentro do arquivo
    public string Content { get; set; } = "";  // o texto do trecho
}
```

Um **chunk** é um pedaço do documento. Dividimos os documentos porque o modelo e a busca
funcionam melhor com trechos curtos e focados do que com arquivos inteiros.

## 1.4 O DbContext

Em `Data/AppDbContext.cs`:

```csharp
using Microsoft.EntityFrameworkCore;

namespace SuporteIa.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<DocumentChunk> Chunks => Set<DocumentChunk>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<DocumentChunk>(e =>
        {
            e.HasIndex(c => new { c.Source, c.Position }).IsUnique();
            e.Property(c => c.Source).HasMaxLength(200);
        });
    }
}
```

## 1.5 Connection string

Em `appsettings.json`, adicione:

```json
"ConnectionStrings": {
  "Default": "Host=localhost;Port=5432;Database=suporte_ia;Username=suporte;Password=suporte_dev"
}
```

> Esta senha é só de desenvolvimento local. Quando existir uma chave real de API (passo 3),
> ela **não** vai em `appsettings.json`. Vamos usar variáveis de ambiente ou *user secrets*.

## 1.6 Registrar no Program.cs

Antes de `var app = builder.Build();` adicione:

```csharp
using Microsoft.EntityFrameworkCore;
using SuporteIa.Api.Data;

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Default")));
```

E um endpoint simples para testar a conexão, antes de `app.Run();`:

```csharp
app.MapGet("/health", async (AppDbContext db) =>
{
    var ok = await db.Database.CanConnectAsync();
    return ok ? Results.Ok(new { status = "ok" }) : Results.Problem("sem conexão com o banco");
});
```

## 1.7 Migration

```bash
dotnet ef migrations add CriaTabelaChunks
dotnet ef database update
```

Confira no banco:

```bash
docker exec -it suporte-ia-db psql -U suporte -d suporte_ia -c "\d \"Chunks\""
```

Você deve ver as colunas `Id`, `Source`, `Position` e `Content`.

## 1.8 Testar

```bash
dotnet run
```

Acesse `/health` no navegador. Deve responder `{"status":"ok"}`.

## Commit

```bash
git add .
git commit -m "feat: API .NET com EF Core e tabela de chunks"
```

## Checklist do passo

- [X] API sobe e `/health` responde `ok`
- [X] Tabela `Chunks` existe no PostgreSQL
- [X] Commit feito e `ROADMAP.md` marcado

## Para pensar

1. Por que o índice único em `Source` + `Position`?
2. O que a migration gerou? Abra a pasta `Migrations` e leia o SQL que o EF vai executar.

Próximo (quando chegar lá, me avise): **Passo 2 — Ingestão e chunking**.
