using Bunit;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using Politikus.Web.Components.Pages;
using Politikus.Web.Models;
using Politikus.Web.Services;

namespace Politikus.Tests;

public class HomePageTests
{
    private sealed class FakeRepo(Candidate[] candidates, Poll[] polls) : ICandidateRepository
    {
        public Task<IReadOnlyList<Candidate>> GetAllAsync() => Task.FromResult<IReadOnlyList<Candidate>>(candidates);
        public Task<IReadOnlyList<string>> GetThemesAsync() => Task.FromResult<IReadOnlyList<string>>([]);
        public Task<Candidate?> GetByIdAsync(string id) => Task.FromResult(candidates.FirstOrDefault(c => c.Id == id));
        public Task<IReadOnlyList<Poll>> GetPollsAsync() => Task.FromResult<IReadOnlyList<Poll>>(polls);
        public Task<IReadOnlyList<RunoffPoll>> GetRunoffsAsync() => Task.FromResult<IReadOnlyList<RunoffPoll>>([]);
    }

    // MudBlazor n'implémente que IAsyncDisposable : le contexte doit être libéré avec `await using`.
    private static BunitContext CreateContext(Candidate[] candidates, Poll[]? polls = null)
    {
        var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        ctx.Services.AddMudServices();
        ctx.Services.AddSingleton<ICandidateRepository>(new FakeRepo(candidates, polls ?? []));
        ctx.Render<MudPopoverProvider>();
        return ctx;
    }

    private static Candidate Make(string id, string name, bool withProposal) => new()
    {
        Id = id,
        Name = name,
        Party = "Parti",
        Proposals = withProposal ? [new Proposal { Theme = "T", Title = "P", SourceUrl = "https://example.org" }] : []
    };

    private static Poll MakePoll(params (string Id, double Pct)[] results) => new()
    {
        Pollster = "Institut",
        FieldworkStart = new DateOnly(2026, 10, 1),
        FieldworkEnd = new DateOnly(2026, 10, 2),
        SampleSize = 1000,
        Scenario = "Test",
        SourceUrl = "https://example.org/poll",
        Results = results.Select(r => new PollResult { CandidateId = r.Id, Percent = r.Pct }).ToList()
    };

    [Fact]
    public async Task Lists_every_candidate()
    {
        await using var ctx = CreateContext([Make("a", "Alice Alpha", true), Make("b", "Bob Bravo", false)]);

        var cut = ctx.Render<Home>();

        Assert.Contains("Alice Alpha", cut.Markup);
        Assert.Contains("Bob Bravo", cut.Markup);
    }

    [Fact]
    public async Task Flags_only_candidates_without_proposals()
    {
        await using var ctx = CreateContext([Make("a", "Alice Alpha", true), Make("b", "Bob Bravo", false)]);

        var cut = ctx.Render<Home>();

        Assert.Equal(1, cut.Markup.Split("Programme à renseigner").Length - 1);
    }

    [Fact]
    public async Task Shows_percentages_and_sorts_candidates_by_voting_intention()
    {
        await using var ctx = CreateContext(
            [Make("a", "Alice Alpha", true), Make("b", "Bob Bravo", true), Make("c", "Carl Charlie", true)],
            [MakePoll(("a", 12.5), ("b", 30))]);

        var text = Text(ctx.Render<Home>());

        Assert.Contains("12,5 %", text);
        Assert.Contains("30 %", text);
        Assert.True(text.IndexOf("Bob Bravo") < text.IndexOf("Alice Alpha"));
        Assert.True(text.IndexOf("Alice Alpha") < text.IndexOf("Carl Charlie"));
    }

    [Fact]
    public async Task Marks_untested_candidates_and_lists_them_last()
    {
        await using var ctx = CreateContext([Make("b", "Bob Bravo", true), Make("a", "Alice Alpha", true)], [MakePoll(("b", 20))]);

        var cut = ctx.Render<Home>();
        var text = Text(cut);

        Assert.Equal(["20 %", "non testé"], cut.FindAll(".intention-badge").Select(b => b.TextContent.Trim()));
        Assert.True(text.IndexOf("Bob Bravo") < text.IndexOf("Alice Alpha"));
    }

    [Fact]
    public async Task Flags_unverified_candidates()
    {
        var unverified = Make("a", "Alice Alpha", true);
        var verified = new Candidate { Id = "b", Name = "Bob Bravo", Party = "Parti", Verified = true };
        await using var ctx = CreateContext([unverified, verified]);

        var text = Text(ctx.Render<Home>());

        Assert.Equal(1, text.Split("Non vérifié").Length - 1);
    }

    private static string Text(IRenderedComponent<Home> cut) => string.Concat(cut.Nodes.Select(n => n.TextContent));
}
