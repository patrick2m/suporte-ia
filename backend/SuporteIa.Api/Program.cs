using Microsoft.EntityFrameworkCore;
using SuporteIa.Api.Data;
using SuporteIa.Api.Ingestion;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Default")));

builder.Services.AddScoped<IngestionService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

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

app.Run();
