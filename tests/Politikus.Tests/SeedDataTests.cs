using Politikus.Web.Models;

namespace Politikus.Tests;

/// <summary>Garde-fous éditoriaux sur Data/candidates.json.</summary>
public class SeedDataTests
{
    private static readonly List<Candidate> Data = TestDb.LoadSeedData();

    [Fact]
    public void Ids_are_unique_and_not_empty()
    {
        Assert.NotEmpty(Data);
        Assert.Equal(Data.Count, Data.Select(c => c.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count());
    }

    [Fact]
    public void Every_proposal_has_an_absolute_https_source_url()
    {
        foreach (var p in Data.SelectMany(c => c.Proposals))
        {
            Assert.True(Uri.TryCreate(p.SourceUrl, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps,
                $"URL de source invalide pour « {p.Title} » : {p.SourceUrl}");
        }
    }

    [Fact]
    public void Verified_candidates_have_proposals_and_a_program_url()
    {
        foreach (var c in Data.Where(c => c.Verified))
        {
            Assert.NotEmpty(c.Proposals);
            Assert.False(string.IsNullOrWhiteSpace(c.ProgramUrl), $"{c.Name} : programUrl manquante");
        }
    }

    [Fact]
    public void Candidates_without_proposals_are_not_marked_verified()
    {
        Assert.All(Data.Where(c => c.Proposals.Count == 0), c => Assert.False(c.Verified, c.Name));
    }

    [Fact]
    public void Every_proposal_targets_an_issue_of_the_survey()
    {
        var issues = TestDb.LoadIssues().Issues.Select(i => i.Name).ToHashSet();
        foreach (var p in Data.SelectMany(c => c.Proposals))
            Assert.True(issues.Contains(p.Theme), $"Enjeu inconnu « {p.Theme} » pour « {p.Title} »");
    }

    [Fact]
    public void Electorates_are_party_groups_of_the_survey()
    {
        var survey = TestDb.LoadIssues();
        foreach (var c in Data.Where(c => c.Electorate is not null))
        {
            Assert.Contains(c.Electorate!, survey.Groups);
            Assert.NotEqual(IssueSurvey.AllVoters, c.Electorate);
        }
    }

    [Fact]
    public void Photos_come_with_a_credit_page()
    {
        Assert.All(Data.Where(c => c.PhotoUrl is not null), c => Assert.False(string.IsNullOrEmpty(c.PhotoCreditUrl), c.Name));
    }
}
