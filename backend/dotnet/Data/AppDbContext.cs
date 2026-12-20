using Microsoft.EntityFrameworkCore;


namespace SuporteIa.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
  public DbSet<DocumentChunk> Chunks => Set<DocumentChunk>();
  public DbSet<Ticket> Tickets => Set<Ticket>();
  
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
    modelBuilder.Entity<Ticket>(e =>
    {
      e.Property(t => t.Email).HasMaxLength(200);
      e.Property(t => t.Question).HasMaxLength(500);
      e.Property(t => t.Conversation).HasColumnType("jsonb");
      e.Property(t => t.CreatedAt).HasDefaultValueSql("now()");
    });
  }
}