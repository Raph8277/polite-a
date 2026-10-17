using Politikus.Web.Models;

namespace Politikus.Web.Components.Shared;

public static class Labels
{
    public static string Of(PoliticalOrientation o) => o switch
    {
        PoliticalOrientation.FarLeft => "Extrême gauche",
        PoliticalOrientation.Left => "Gauche",
        PoliticalOrientation.Center => "Centre",
        PoliticalOrientation.Right => "Droite",
        PoliticalOrientation.FarRight => "Extrême droite",
        _ => "Autre"
    };

    public static string Of(CandidacyStatus s) =>
        s == CandidacyStatus.Declared ? "Déclaré" : "Potentiel";
}
