namespace Politeia.Web.Services;

/// <summary>Les attitudes de Plito (fichiers wwwroot/img/plito/&lt;pose&gt;.png, découpés dans la planche de personnages).</summary>
public enum PlitoPose
{
    Debout,
    Salut,
    Reflechit,
    Pouce,
    PoingsHanches,
    BrasCroises,
    GardeAVous,
    Rire,
    Surpris,
    Gene,
    Court,
    Saute
}

/// <summary>Une réplique de Plito, la mascotte qui guide le visiteur d'une page à l'autre.</summary>
/// <param name="Title">Accroche courte, affichée en gras.</param>
/// <param name="Message">Ce que la page permet de faire, en une ou deux phrases.</param>
/// <param name="Pose">Attitude de Plito sur cette page.</param>
/// <param name="NextHref">Étape suivante du parcours, ou <c>null</c> en fin de parcours.</param>
/// <param name="NextLabel">Libellé du bouton vers l'étape suivante.</param>
public sealed record PlitoTip(string Title, string Message, PlitoPose Pose, string? NextHref = null, string? NextLabel = null);

/// <summary>
/// Le fil rouge de Plito : une réplique par page, enchaînées dans un parcours
/// Accueil → Actualités → Candidats → Enjeux → Second tour → Comparer → Accueil.
/// </summary>
public static class PlitoScript
{
    public const string Home = "/";

    /// <summary>Chemin public de l'image d'une pose.</summary>
    public static string ImageOf(PlitoPose pose) => pose switch
    {
        PlitoPose.PoingsHanches => "img/plito/poings-hanches.png",
        PlitoPose.BrasCroises => "img/plito/bras-croises.png",
        PlitoPose.GardeAVous => "img/plito/garde-a-vous.png",
        _ => $"img/plito/{pose.ToString().ToLowerInvariant()}.png"
    };

    private static readonly PlitoTip Welcome = new(
        "Bonjour, moi c'est Plito !",
        "Je vous guide dans la présidentielle 2027. Ici, l'essentiel d'un coup d'œil : qui mène, les duels testés et ce qui préoccupe les électeurs. Pas sûr de savoir par où commencer ? Suivez mes flèches.",
        PlitoPose.Salut, "/actualites", "Voir ce que dit la presse");

    private static readonly PlitoTip Issues = new(
        "Ce qui compte pour les électeurs",
        "Les enjeux sont classés par importance pour les Français. Cliquez sur un enjeu du tableau pour lire ce que propose chaque candidat.",
        PlitoPose.Reflechit, "/second-tour", "Passer au second tour");

    // L'ordre compte : le premier préfixe qui correspond l'emporte (« /candidats » avant « /candidat/ »).
    private static readonly (string Prefix, PlitoTip Tip)[] Lines =
    [
        ("/tableau-de-bord", Welcome),
        ("/actualites", new(
            "Quoi de neuf dans la campagne ?",
            "Les derniers articles, mis à jour automatiquement. Filtrez par candidat ou par média pour suivre un sujet précis.",
            PlitoPose.Court, "/candidats", "Découvrir les candidats")),
        ("/candidats", new(
            "Voici les candidats",
            "Ils sont classés par intention de vote au premier tour. Changez de sondage dans le menu : l'ordre peut bouger ! Cliquez sur un nom pour ouvrir sa fiche.",
            PlitoPose.PoingsHanches, "/enjeux", "Explorer les enjeux")),
        ("/candidat/", new(
            "Une fiche candidat",
            "Son parcours dans les sondages et ses propositions, chacune avec sa source. Curieux de le confronter aux autres ?",
            PlitoPose.Debout, "/comparer", "Le comparer aux autres")),
        ("/enjeux", Issues),
        ("/par-theme", Issues),
        ("/second-tour", new(
            "Et au second tour ?",
            "Voici les duels testés par les instituts. Petit rappel de Plito : un sondage est une photo du moment, pas une prédiction !",
            PlitoPose.BrasCroises, "/comparer", "Comparer les programmes")),
        ("/comparer", new(
            "À vous de juger !",
            "Choisissez quelques candidats et un enjeu : leurs propositions s'affichent côte à côte. Je ne donne pas de consigne de vote, promis.",
            PlitoPose.Pouce, Home, "Revenir à l'accueil")),
        ("/memo", new(
            "En route pour le guide civique !",
            "Loi, présidentielle, législatives, dissolution, 49.3, ordonnances… Choisissez un parcours, je vous l'explique pas à pas, et un petit quiz vous attend à la fin.",
            PlitoPose.GardeAVous, Home, "Retour à la campagne")),
        ("/veille", new(
            "Dans les coulisses",
            "Ce que les tâches automatiques ont repéré. Les propositions sourcées s'ajoutent seules aux enjeux ; le reste attend votre feu vert.",
            PlitoPose.PoingsHanches)),
    ];

    /// <summary>Pages qui mettent déjà Plito en scène (guide civique) : la bulle générale y est masquée.</summary>
    public static bool HasOwnPlito(string path) =>
        ("/" + path.Split('?', '#')[0].TrimStart('/')).StartsWith("/memo", StringComparison.OrdinalIgnoreCase);

    /// <summary>Réplique pour un chemin relatif (« /enjeux », « /candidat/x?y »), ou <c>null</c> si Plito n'a rien à dire.</summary>
    public static PlitoTip? For(string path)
    {
        var clean = "/" + path.Split('?', '#')[0].TrimStart('/');
        if (clean == Home) return Welcome;
        foreach (var (prefix, tip) in Lines)
        {
            if (clean.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                return tip;
        }
        return null;
    }
}
