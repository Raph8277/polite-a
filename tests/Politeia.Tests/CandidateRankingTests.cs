using Politeia.Web.Models;
using Politeia.Web.Services;

namespace Politeia.Tests;

public class CandidateRankingTests
{
    private static Candidate C(string id, string name) => new() { Id = id, Name = name, Party = "P" };

    private static Poll Poll(DateOnly end, params (string Id, double Pct)[] results) => new()
    {
        Pollster = "Institut",
        FieldworkStart = end.AddDays(-1),
        FieldworkEnd = end,
        SampleSize = 1000,
        Scenario = "S",
        SourceUrl = "https://example.org",
        Results = results.Select(r => new PollResult { CandidateId = r.Id, Percent = r.Pct }).ToList()
    };

    private static readonly DateOnly Oct14 = new(2026, 10, 14);

    [Fact]
    public void Ranks_by_average_intention_across_scenarios()
    {
        var ranked = CandidateRanking.Rank(
            [C("a", "Alpha"), C("b", "Bravo")],
            [Poll(Oct14, ("a", 10), ("b", 20)), Poll(Oct14, ("a", 20))]);

        Assert.Equal(["b", "a"], ranked.Select(r => r.Candidate.Id)); // b = 20, a = (10 + 20) / 2 = 15
        Assert.Equal(15, ranked[1].Intention);
        Assert.Equal(2, ranked[1].ScenarioCount);
    }

    [Fact]
    public void Untested_candidates_come_last_in_alphabetical_order()
    {
        var ranked = CandidateRanking.Rank(
            [C("z", "Zoé"), C("e", "Élise"), C("a", "Alpha")],
            [Poll(Oct14, ("a", 5))]);

        Assert.Equal(["Alpha", "Élise", "Zoé"], ranked.Select(r => r.Candidate.Name));
        Assert.Null(ranked[1].Intention);
        Assert.Equal(0, ranked[1].ScenarioCount);
    }

    [Fact]
    public void Withdrawn_candidates_leave_the_ranking()
    {
        var withdrawn = new Candidate { Id = "b", Name = "Bravo", Party = "P", Status = CandidacyStatus.Withdrawn };
        var ranked = CandidateRanking.Rank([C("a", "Alpha"), withdrawn], [Poll(Oct14, ("a", 10), ("b", 20))]);

        Assert.Equal(["a"], ranked.Select(r => r.Candidate.Id));
    }

    [Fact]
    public void Ignores_polls_older_than_the_window()
    {
        var old = Oct14.AddDays(-(CandidateRanking.WindowDays + 1));
        var ranked = CandidateRanking.Rank(
            [C("a", "Alpha"), C("b", "Bravo")],
            [Poll(old, ("a", 50)), Poll(Oct14, ("a", 10), ("b", 20))]);

        Assert.Equal("b", ranked[0].Candidate.Id);
        Assert.Equal(10, ranked[1].Intention);
    }

    [Fact]
    public void Real_data_puts_the_poll_leader_first_and_untested_candidates_last()
    {
        var ranked = CandidateRanking.Rank(TestDb.LoadSeedData(), TestDb.LoadPolls());

        Assert.Equal("marine-le-pen", ranked[0].Candidate.Id);
        var firstUntested = ranked.ToList().FindIndex(r => r.Intention is null);
        Assert.True(firstUntested > 0);
        Assert.All(ranked.Skip(firstUntested), r => Assert.Null(r.Intention));
    }
}
