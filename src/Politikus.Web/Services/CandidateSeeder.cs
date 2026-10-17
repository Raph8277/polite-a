using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Politikus.Web.Models;

namespace Politikus.Web.Services;

/// <summary>
/// Importe Data/candidates.json, polls.json et runoffs.json (sources éditoriales) dans la base SQLite.
/// Le contenu est remplacé à chaque démarrage : les JSON restent la référence.
/// </summary>
public static class CandidateSeeder
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public static List<Candidate> Parse(Stream json) =>
        JsonSerializer.Deserialize<List<Candidate>>(json, Options) ?? [];

    public static List<Poll> ParsePolls(Stream json) =>
        JsonSerializer.Deserialize<List<Poll>>(json, Options) ?? [];

    public static List<RunoffPoll> ParseRunoffs(Stream json) =>
        JsonSerializer.Deserialize<List<RunoffPoll>>(json, Options) ?? [];

    public static async Task SeedAsync(PolitikusDbContext db, IEnumerable<Candidate> candidates, IEnumerable<Poll>? polls = null, IEnumerable<RunoffPoll>? runoffs = null)
    {
        await db.Database.EnsureCreatedAsync();
        await using var tx = await db.Database.BeginTransactionAsync();
        await db.RunoffPolls.ExecuteDeleteAsync();
        await db.PollResults.ExecuteDeleteAsync();
        await db.Polls.ExecuteDeleteAsync();
        await db.Proposals.ExecuteDeleteAsync();
        await db.Candidates.ExecuteDeleteAsync();
        db.Candidates.AddRange(candidates);
        if (polls is not null) db.Polls.AddRange(polls);
        if (runoffs is not null) db.RunoffPolls.AddRange(runoffs);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }
}

