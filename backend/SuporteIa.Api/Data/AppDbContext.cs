using Microsoft.EntityFrameworkCore;


namespace SuporteIa.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
  public DbSet<DocumentChunk> Chunks => Set<DocumentChunk>();
  
  protected override void OnModelCreating(ModelBuilder modelBuilder)
  {
    modelBuilder.HasPostgresExtension("vector");
    modelBuilder.Entity<DocumentChunk>(e =>
    {
      e.HasIndex(c => new { c.Source, c.Position }).IsUnique();
      e.Property(c => c.Source).HasMaxLength(200);
      e.Property(c => c.Embedding).HasColumnType("vector(768)");
      e.Property(c => c.ContentHash).HasMaxLength(64);
    });
  }
}