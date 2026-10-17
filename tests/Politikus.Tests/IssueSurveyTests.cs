using Politikus.Web.Models;

namespace Politikus.Tests;

/// <summary>Garde-fous sur Data/issues.json et sur les calculs de classement.</summary>
public class IssueSurveyTests
{
    private static readonly IssueSurvey Survey = TestDb.LoadIssues();

    [Fact]
    public void Survey_is_sourced_and_has_the_15_issues()
    {
        Assert.Equal(15, Survey.Issues.Count);
        Assert.Equal(Survey.Issues.Count, Survey.Issues.Select(i => i.Name).Distinct().Count());
        Assert.StartsWith("https://", Survey.SourceUrl);
        Assert.Equal(IssueSurvey.AllVoters, Survey.Groups[0]);
    }

    [Fact]
    public void Every_issue_has_one_valid_value_per_group()
    {
        Assert.All(Survey.Issues, i =>
        {
            Assert.Equal(Survey.Groups.Count, i.Values.Length);
            Assert.All(i.Values, v => Assert.InRange(v, 0, 100));
        });
    }

    [Fact]
    public void Issues_are_sorted_by_importance_for_all_voters()
    {
        Assert.Equal("Le pouvoir d'achat", Survey.Issues[0].Name);
        Assert.Equal(Survey.Issues.Select(i => i.Total).OrderByDescending(t => t), Survey.Issues.Select(i => i.Total));
    }

    [Fact]
    public void RankFor_orders_issues_by_the_group_priorities()
    {
        // Chez les sympathisants RN, l'immigration (72 %) passe devant la santé (52 %).
        var rn = Survey.RankFor("Rassemblement national").Select(x => x.Issue.Name).ToList();
        Assert.Equal("Le pouvoir d'achat", rn[0]);
        Assert.True(rn.IndexOf("L'immigration") < rn.IndexOf("Le système de santé"));

        // Chez les sympathisants LFI, les inégalités sociales arrivent en tête (73 %).
        Assert.Equal("Les inégalités sociales", Survey.RankFor("La France insoumise").First().Issue.Name);
    }

    [Fact]
    public void PercentFor_returns_null_for_an_unknown_group()
    {
        Assert.Null(Survey.PercentFor(Survey.Issues[0], "Groupe inconnu"));
        Assert.Equal(68, Survey.PercentFor(Survey.Issues[0], IssueSurvey.AllVoters));
    }
}
