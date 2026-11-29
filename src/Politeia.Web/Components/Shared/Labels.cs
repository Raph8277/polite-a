using Politeia.Web.Models;

namespace Politeia.Web.Components.Shared;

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

    public static string Of(CandidacyStatus s) => s switch
    {
        CandidacyStatus.Declared => "Déclaré",
        CandidacyStatus.Withdrawn => "Retiré",
        _ => "Potentiel"
    };
}
