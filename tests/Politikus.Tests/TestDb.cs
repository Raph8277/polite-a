using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Politikus.Web.Models;
using Politikus.Web.Services;

namespace Politikus.Tests;

/// <summary>Base SQLite en mémoire, partagée par toutes les connexions de la factory.</summary>
public sealed class TestDb : IDbContextFactory<PolitikusDbContext>, IDisposable
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly DbContextOptions<PolitikusDbContext> _options;

    public TestDb()
    {
        _connection.Open();
        _options = new DbContextOptionsBuilder<PolitikusDbContext>().UseSqlite(_connection).Options;
    }

    public PolitikusDbContext CreateDbContext() => new(_options);

    public static List<Candidate> LoadSeedData()
    {
        using var stream = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "candidates.json"));
        return CandidateSeeder.Parse(stream);
    }

    public static IssueSurvey LoadIssues()
    {
        using var stream = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "issues.json"));
        return IssueCatalog.Load(stream);
    }

    public static List<Poll> LoadPolls()
    {
        using var stream = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "polls.json"));
        return CandidateSeeder.ParsePolls(stream);
    }

    public async Task SeedAsync(IEnumerable<Candidate> candidates, IEnumerable<Poll>? polls = null)
    {
        await using var db = CreateDbContext();
        await CandidateSeeder.SeedAsync(db, candidates, polls);
    }

    public void Dispose() => _connection.Dispose();
}
