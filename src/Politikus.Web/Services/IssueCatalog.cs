using System.Text.Json;
using Politikus.Web.Models;

namespace Politikus.Web.Services;

/// <summary>Enquête sur les enjeux, chargée une fois depuis Data/issues.json.</summary>
public interface IIssueCatalog
{
    IssueSurvey Survey { get; }
}

public sealed class IssueCatalog(IssueSurvey survey) : IIssueCatalog
{
    private static readonly JsonSerializerOptions Options = new() { PropertyNameCaseInsensitive = true };

    public IssueSurvey Survey { get; } = survey;

    public static IssueSurvey Load(Stream json)
    {
        var survey = JsonSerializer.Deserialize<IssueSurvey>(json, Options)
                     ?? throw new InvalidDataException("issues.json vide");
        survey.Issues.Sort((a, b) => b.Total.CompareTo(a.Total));
        return survey;
    }
}
