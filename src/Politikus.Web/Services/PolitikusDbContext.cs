using Microsoft.EntityFrameworkCore;
using Politikus.Web.Models;

namespace Politikus.Web.Services;

public sealed class PolitikusDbContext(DbContextOptions<PolitikusDbContext> options) : DbContext(options)
{
    public DbSet<Candidate> Candidates => Set<Candidate>();
    public DbSet<Proposal> Proposals => Set<Proposal>();
    public DbSet<Poll> Polls => Set<Poll>();
    public DbSet<PollResult> PollResults => Set<PollResult>();
    public DbSet<RunoffPoll> RunoffPolls => Set<RunoffPoll>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Candidate>(e =>
        {
            e.HasKey(c => c.Id);
            e.Property(c => c.Status).HasConversion<string>();
            e.Property(c => c.Orientation).HasConversion<string>();
            e.HasMany(c => c.Proposals).WithOne().HasForeignKey(p => p.CandidateId)
                .OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<Proposal>().HasIndex(p => p.Theme);
        b.Entity<Poll>().HasMany(p => p.Results).WithOne().HasForeignKey(r => r.PollId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<PollResult>().HasOne<Candidate>().WithMany().HasForeignKey(r => r.CandidateId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<RunoffPoll>(e =>
        {
            e.HasOne<Candidate>().WithMany().HasForeignKey(r => r.CandidateA).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<Candidate>().WithMany().HasForeignKey(r => r.CandidateB).OnDelete(DeleteBehavior.Cascade);
        });
    }
}

