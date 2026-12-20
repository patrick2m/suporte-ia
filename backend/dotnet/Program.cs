using Microsoft.EntityFrameworkCore;
using SuporteIa.Api.Data;
using SuporteIa.Api.Ingestion;
using SuporteIa.Api.Ai;
using SuporteIa.Api.Search;
using SuporteIa.Api.Chat;
using SuporteIa.Api.Tickets;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Default"), o => o.UseVector()));

builder.Services.AddScoped<IngestionService>();
builder.Services.AddScoped<SearchService>();
builder.Services.AddHttpClient<IEmbeddingService, OllamaEmbeddingService>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Ollama:BaseUrl"]!);
    client.Timeout = TimeSpan.FromMinutes(5);
});
builder.Services.AddHttpClient<IChatService, OllamaChatService>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Ollama:BaseUrl"]!);
    client.Timeout = TimeSpan.FromMinutes(5);
});
builder.Services.AddScoped<SupportService>();
builder.Services.AddScoped<TicketService>();

builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
    policy.WithOrigins(builder.Configuration["Frontend:Origin"]!)
        .AllowAnyHeader()
        .AllowAnyMethod()));

builder.Services.AddProblemDetails();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
}

app.UseExceptionHandler(new ExceptionHandlerOptions
{
    StatusCodeSelector = ex => ex is HttpRequestException or TaskCanceledException
        ? StatusCodes.Status503ServiceUnavailable : StatusCodes.Status500InternalServerError
});

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseCors();

app.MapGet("/health", async (AppDbContext db) =>
{
    var ok = await db.Database.CanConnectAsync();
    return ok ? Results.Ok(new { status = "ok" }) : Results.Problem("sem conexão com o banco");
});

app.MapGet("/ingest/preview", (IConfiguration config, IWebHostEnvironment env) =>
{
    var folder = Path.GetFullPath(Path.Combine(env.ContentRootPath, config["KnowledgeBase:Path"]!));

    return Directory.GetFiles(folder, "*.md").Select(file => new
    {
        Source = Path.GetFileName(file),
        Chunks = MarkdownChunker.Split(File.ReadAllText(file))
    });
});

app.MapPost("/ingest", async (IngestionService ingestion, CancellationToken ct) => 
    Results.Ok(await ingestion.IngestAllAsync(ct)));

app.MapGet("/embed/test", async (string text, IEmbeddingService embeddings, CancellationToken ct) =>
{
    var vector = await embeddings.EmbedQueryAsync(text, ct);
    return new { Dimensions = vector.Length, First = vector.Take(5) };
});

app.MapGet("/search", async (string q, SearchService search, CancellationToken ct, int top = 4) =>
{
    if (string.IsNullOrWhiteSpace(q)) return Results.BadRequest(new { error = "informe a pergunta em q" });
    return Results.Ok(await search.SearchAsync(q, Math.Clamp(top, 1, 10), ct));
});

app.MapPost("/chat", async (ChatRequest request, SupportService support, CancellationToken ct) =>
{
    if (string.IsNullOrWhiteSpace(request.Question)) return Results.BadRequest(new { error = "informe a pergunta" });
    if (request.Question.Length > 500) return Results.BadRequest(new { error = "a pergunta deve ter até 500 caracteres" });
    return Results.Ok(await support.AnswerAsync(request.Question, request.History, ct));
});

app.MapPost("/chat/stream", (ChatRequest request, SupportService support, CancellationToken ct) =>
{
    if (string.IsNullOrWhiteSpace(request.Question)) return Results.BadRequest(new { error = "informe a pergunta" });
    if (request.Question.Length > 500) return Results.BadRequest(new { error = "a pergunta deve ter até 500 caracteres" });
    return TypedResults.ServerSentEvents(support.StreamAsync(request.Question, request.History, ct));
});

app.MapPost("/tickets", async (TicketRequest request, TicketService tickets, CancellationToken ct) =>
{
    var error = TicketService.Validate(request);
    if (error is not null) return Results.BadRequest(new { error });
    return Results.Json(await tickets.CreateAsync(request, ct), statusCode: StatusCodes.Status201Created);
});

app.Run();
