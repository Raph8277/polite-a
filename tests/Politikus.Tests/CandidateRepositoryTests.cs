using Politikus.Web.Models;
using Politikus.Web.Services;

namespace Politikus.Tests;

public class CandidateRepositoryTests : IDisposable
{
    private readonly TestDb _db = new();

    private static Candidate Make(string id, string name, params (string Theme, string Title)[] proposals) => new()
    {
        Id = id,
        Name = name,
        Party = "Parti",
        Proposals = proposals.Select(p => new Proposal { Theme = p.Theme, Title = p.Title, SourceUrl = "https://example.org" }).ToList()
    };

    [Fact]
    public async Task GetAll_returns_candidates_ordered_by_name_with_proposals()
    {
        await _db.SeedAsync([Make("b", "Bravo", ("Santé", "X")), Make("a", "Alpha")]);

        var all = await new CandidateRepository(_db).GetAllAsync();

        Assert.Equal(["Alpha", "Bravo"], all.Select(c => c.Name));
        Assert.Single(all[1].Proposals);
    }

    [Fact]
    public async Task GetById_returns_null_when_unknown()
    {
        await _db.SeedAsync([Make("a", "Alpha")]);
        var repo = new CandidateRepository(_db);

        Assert.NotNull(await repo.GetByIdAsync("a"));
        Assert.Null(await repo.GetByIdAsync("zzz"));
    }

    [Fact]
    public async Task GetThemes_returns_distinct_sorted_themes()
    {
        await _db.SeedAsync([
            Make("a", "Alpha", ("Travail", "1"), ("Santé", "2")),
            Make("b", "Bravo", ("Travail", "3"))]);

        Assert.Equal(["Santé", "Travail"], await new CandidateRepository(_db).GetThemesAsync());
    }

    [Fact]
    public async Task Seeding_twice_replaces_content_instead_of_duplicating()
    {
        await _db.SeedAsync([Make("a", "Alpha", ("Santé", "1"))]);
        await _db.SeedAsync([Make("a", "Alpha", ("Santé", "1"))]);

        var all = await new CandidateRepository(_db).GetAllAsync();

        Assert.Single(all);
        Assert.Single(all[0].Proposals);
    }

    [Fact]
    public async Task Real_seed_file_loads_into_the_database()
    {
        var data = TestDb.LoadSeedData();
        await _db.SeedAsync(data);

        var all = await new CandidateRepository(_db).GetAllAsync();

        Assert.Equal(data.Count, all.Count);
        Assert.Equal(data.Sum(c => c.Proposals.Count), all.Sum(c => c.Proposals.Count));
    }

    public void Dispose() => _db.Dispose();
}
