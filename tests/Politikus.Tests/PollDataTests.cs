using Politikus.Web.Services;

namespace Politikus.Tests;

/// <summary>Garde-fous éditoriaux sur Data/polls.json.</summary>
public class PollDataTests : IDisposable
{
    private static readonly List<Web.Models.Poll> Polls = TestDb.LoadPolls();
    private readonly TestDb _db = new();

    [Fact]
    public void Polls_are_not_empty_and_sourced()
    {
        Assert.NotEmpty(Polls);
        foreach (var p in Polls)
        {
            Assert.True(Uri.TryCreate(p.SourceUrl, UriKind.Absolute, out var u) && u.Scheme == Uri.UriSchemeHttps, p.Label);
            Assert.True(p.FieldworkStart <= p.FieldworkEnd, p.Label);
            Assert.True(p.SampleSize > 0, p.Label);
        }
    }

    [Fact]
    public void Every_result_references_a_known_candidate_once_per_poll()
    {
        var ids = TestDb.LoadSeedData().Select(c => c.Id).ToHashSet();
        foreach (var p in Polls)
        {
            Assert.All(p.Results, r => Assert.Contains(r.CandidateId, ids));
            Assert.Equal(p.Results.Count, p.Results.Select(r => r.CandidateId).Distinct().Count());
        }
    }

    [Fact]
    public void Percentages_are_valid_and_scenarios_add_up_to_about_100()
    {
        foreach (var p in Polls)
        {
            Assert.All(p.Results, r => Assert.InRange(r.Percent, 0, 100));
            Assert.InRange(p.Results.Sum(r => r.Percent), 99, 101.5);
        }
    }

    [Fact]
    public async Task Polls_load_into_the_database_newest_first()
    {
        await _db.SeedAsync(TestDb.LoadSeedData(), Polls);

        var loaded = await new CandidateRepository(_db).GetPollsAsync();

        Assert.Equal(Polls.Count, loaded.Count);
        Assert.Equal(Polls.Sum(p => p.Results.Count), loaded.Sum(p => p.Results.Count));
        Assert.Equal(loaded.OrderByDescending(p => p.FieldworkEnd).Select(p => p.FieldworkEnd), loaded.Select(p => p.FieldworkEnd));
    }

    public void Dispose() => _db.Dispose();
}
