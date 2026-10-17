using Politikus.Web.Models;
using Politikus.Web.Services;

namespace Politikus.Tests;

public class RunoffTests
{
    private static readonly List<RunoffPoll> Data = LoadRunoffs();

    private static List<RunoffPoll> LoadRunoffs()
    {
        using var stream = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "runoffs.json"));
        return CandidateSeeder.ParseRunoffs(stream);
    }

    private static Candidate C(string id) => new() { Id = id, Name = id, Party = "P" };

    private static RunoffPoll R(string a, double pa, string b, double pb, DateOnly end, string pollster = "Institut") => new()
    {
        Pollster = pollster, FieldworkStart = end.AddDays(-2), FieldworkEnd = end, SampleSize = 1000,
        SourceUrl = "https://example.org", CandidateA = a, PercentA = pa, CandidateB = b, PercentB = pb
    };

    private static readonly DateOnly Oct = new(2026, 10, 8);

    // --- Données

    [Fact]
    public void Seed_file_is_sourced_and_consistent()
    {
        Assert.NotEmpty(Data);
        var ids = TestDb.LoadSeedData().Select(c => c.Id).ToHashSet();
        Assert.All(Data, p =>
        {
            Assert.StartsWith("https://", p.SourceUrl);
            Assert.Contains(p.CandidateA, ids);
            Assert.Contains(p.CandidateB, ids);
            Assert.NotEqual(p.CandidateA, p.CandidateB);
            Assert.InRange(p.PercentA + p.PercentB, 99, 101);
            Assert.True(p.FieldworkStart <= p.FieldworkEnd);
            Assert.True(p.SampleSize > 0);
        });
    }

    [Fact]
    public void Latest_harris_figures_match_the_published_report()
    {
        // Rapport Toluna-Harris Interactive vague 7 (5-8 octobre 2026), page 29.
        var philippe = Data.Single(p => p.CandidateA == "edouard-philippe" && p.FieldworkEnd == Oct);
        Assert.Equal((44, 56), (philippe.PercentA, philippe.PercentB));
        var melenchon = Data.Single(p => p.CandidateA == "jean-luc-melenchon" && p.FieldworkEnd == Oct);
        Assert.Equal((33, 67), (melenchon.PercentA, melenchon.PercentB));
    }

    // --- Analyse

    [Fact]
    public void Duel_average_uses_only_the_recent_window()
    {
        var old = Oct.AddDays(-(RunoffAnalysis.WindowDays + 5));
        var duel = RunoffAnalysis.Duels(
            [R("a", 40, "b", 60, Oct), R("a", 46, "b", 54, Oct.AddDays(-10)), R("a", 60, "b", 40, old)],
            [C("a"), C("b")]).Single();

        Assert.Equal(43, duel.AverageA);
        Assert.Equal(57, duel.AverageB);
        Assert.Equal(2, duel.RecentPollCount);
        Assert.Equal(3, duel.History.Count);
        Assert.Equal(old, duel.History[0].Date); // historique chronologique
        Assert.Equal("b", duel.Leader!.Id);
        Assert.Equal(14, duel.Gap);
        Assert.False(duel.WithinMargin);
    }

    [Fact]
    public void Small_gap_is_flagged_as_within_the_margin_of_error()
    {
        var duel = RunoffAnalysis.Duels([R("a", 48, "b", 52, Oct)], [C("a"), C("b")]).Single();
        Assert.True(duel.WithinMargin);

        var tie = RunoffAnalysis.Duels([R("a", 50, "b", 50, Oct)], [C("a"), C("b")]).Single();
        Assert.Null(tie.Leader);
    }

    [Fact]
    public void Duels_are_ordered_by_first_round_plausibility()
    {
        var candidates = new[] { C("lp"), C("x"), C("y") };
        var ranking = new List<RankedCandidate> { new(candidates[0], 35, 1), new(candidates[1], 5, 1), new(candidates[2], 15, 1) };
        var duels = RunoffAnalysis.Duels([R("x", 40, "lp", 60, Oct), R("y", 45, "lp", 55, Oct.AddDays(-30))], candidates);

        Assert.Equal(["y", "x"], RunoffAnalysis.OrderByPlausibility(duels, ranking).Select(d => d.A.Id));
    }

    [Fact]
    public void Polls_with_unknown_candidates_are_ignored()
    {
        Assert.Empty(RunoffAnalysis.Duels([R("a", 40, "inconnu", 60, Oct)], [C("a")]));
    }
}
