using Microsoft.EntityFrameworkCore;
using Politikus.Web.Models;

namespace Politikus.Web.Services;

public interface ICandidateRepository
{
    Task<IReadOnlyList<Candidate>> GetAllAsync();
    Task<IReadOnlyList<string>> GetThemesAsync();
    Task<Candidate?> GetByIdAsync(string id);
    Task<IReadOnlyList<Poll>> GetPollsAsync();
    Task<IReadOnlyList<RunoffPoll>> GetRunoffsAsync();
}

public sealed class CandidateRepository(IDbContextFactory<PolitikusDbContext> factory) : ICandidateRepository
{
    public async Task<IReadOnlyList<Candidate>> GetAllAsync()
    {
        await using var db = await factory.CreateDbContextAsync();
        return await db.Candidates.AsNoTracking().Include(c => c.Proposals)
            .OrderBy(c => c.Name).ToListAsync();
    }

    public async Task<IReadOnlyList<string>> GetThemesAsync()
    {
        await using var db = await factory.CreateDbContextAsync();
        return await db.Proposals.Select(p => p.Theme).Distinct().OrderBy(t => t).ToListAsync();
    }

    public async Task<Candidate?> GetByIdAsync(string id)
    {
        await using var db = await factory.CreateDbContextAsync();
        return await db.Candidates.AsNoTracking().Include(c => c.Proposals)
            .FirstOrDefaultAsync(c => c.Id == id);
    }

    public async Task<IReadOnlyList<Poll>> GetPollsAsync()
    {
        await using var db = await factory.CreateDbContextAsync();
        return await db.Polls.AsNoTracking().Include(p => p.Results)
            .OrderByDescending(p => p.FieldworkEnd).ThenBy(p => p.Pollster).ThenBy(p => p.Id).ToListAsync();
    }

    public async Task<IReadOnlyList<RunoffPoll>> GetRunoffsAsync()
    {
        await using var db = await factory.CreateDbContextAsync();
        return await db.RunoffPolls.AsNoTracking().OrderByDescending(p => p.FieldworkEnd).ToListAsync();
    }
}
