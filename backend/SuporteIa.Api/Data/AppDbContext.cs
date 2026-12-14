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