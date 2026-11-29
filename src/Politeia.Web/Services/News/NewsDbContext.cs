using Microsoft.EntityFrameworkCore;
using Politeia.Web.Models;

namespace Politeia.Web.Services.News;

/// <summary>
/// Base persistante (actualités et veille), distincte de la base de référence : celle-ci est reconstruite
/// à chaque démarrage, alors que le fil d'actualité et les validations s'accumulent dans le temps.
/// </summary>
public sealed class NewsDbContext(DbContextOptions<NewsDbContext> options) : DbContext(options)
{
    public DbSet<NewsItem> Items => Set<NewsItem>();
    public DbSet<ReviewItem> ReviewItems => Set<ReviewItem>();
    public DbSet<ProgramSnapshot> ProgramSnapshots => Set<ProgramSnapshot>();
    public DbSet<DailyBrief> DailyBriefs => Set<DailyBrief>();
    public DbSet<JobState> JobStates => Set<JobState>();
    public DbSet<IssueFillAttempt> IssueFillAttempts => Set<IssueFillAttempt>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<NewsItem>(e =>
        {
            e.HasIndex(n => n.Url).IsUnique();
            e.HasIndex(n => n.PublishedUtc);
            e.PrimitiveCollection(n => n.CandidateIds);
        });
        b.Entity<ReviewItem>(e =>
        {
            e.HasIndex(r => r.Key).IsUnique();
            e.HasIndex(r => r.Status);
            e.Property(r => r.Kind).HasConversion<string>();
            e.Property(r => r.Status).HasConversion<string>();
        });
        b.Entity<ProgramSnapshot>().HasKey(s => s.CandidateId);
        b.Entity<DailyBrief>().HasIndex(d => d.Day).IsUnique();
        b.Entity<JobState>().HasKey(j => j.Name);
        b.Entity<IssueFillAttempt>().HasKey(a => a.CandidateId);
    }

    /// <summary>
    /// Crée la base si besoin, puis les tables ajoutées depuis sa création (EnsureCreated ne le fait pas
    /// sur une base existante). Suffisant tant que le schéma ne fait qu'ajouter des tables.
    /// </summary>
    public async Task EnsureSchemaAsync(CancellationToken ct = default)
    {
        await Database.EnsureCreatedAsync(ct);
        var script = Database.GenerateCreateScript()
            .Replace("CREATE TABLE ", "CREATE TABLE IF NOT EXISTS ")
            .Replace("CREATE UNIQUE INDEX ", "CREATE UNIQUE INDEX IF NOT EXISTS ")
            .Replace("CREATE INDEX ", "CREATE INDEX IF NOT EXISTS ");
        foreach (var statement in script.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (statement.StartsWith("CREATE", StringComparison.OrdinalIgnoreCase))
                await Database.ExecuteSqlRawAsync(statement, ct);
        }
    }
}
