using MudBlazor;

namespace Politeia.Web.Services;

/// <summary>Une fonction exercée sur une période (président, Premier ministre, cohabitation).</summary>
/// <param name="To"><c>null</c> si la fonction est toujours exercée à la date de rédaction.</param>
public sealed record Tenure(string Name, DateOnly From, DateOnly? To, string? Note = null);

/// <summary>Un événement ponctuel de la frise (dissolution, référendum, censure…).</summary>
public sealed record RepublicEvent(DateOnly Date, string Kind, string Title, string Text);

/// <summary>La Ve République en frise : présidents, Premiers ministres, cohabitations et grands événements.</summary>
public static class FifthRepublic
{
    public static readonly DateOnly Start = new(1959, 1, 1);
    public static readonly DateOnly End = new(2027, 12, 31);

    /// <summary>Date de mise à jour de la liste des Premiers ministres (à revérifier après tout changement de gouvernement).</summary>
    public const string AsOf = "2025";

    public static IReadOnlyList<Tenure> Presidents { get; } =
    [
        new("Charles de Gaulle", new(1959, 1, 8), new(1969, 4, 28)),
        new("Alain Poher", new(1969, 4, 28), new(1969, 6, 20), "Intérim, en tant que président du Sénat"),
        new("Georges Pompidou", new(1969, 6, 20), new(1974, 4, 2), "Mort en fonctions"),
        new("Alain Poher", new(1974, 4, 2), new(1974, 5, 27), "Second intérim"),
        new("Valéry Giscard d'Estaing", new(1974, 5, 27), new(1981, 5, 21)),
        new("François Mitterrand", new(1981, 5, 21), new(1995, 5, 17), "Deux septennats"),
        new("Jacques Chirac", new(1995, 5, 17), new(2007, 5, 16), "Un septennat puis un quinquennat"),
        new("Nicolas Sarkozy", new(2007, 5, 16), new(2012, 5, 15)),
        new("François Hollande", new(2012, 5, 15), new(2017, 5, 14)),
        new("Emmanuel Macron", new(2017, 5, 14), null, "Réélu en 2022 ; fin du mandat en mai 2027"),
    ];

    public static IReadOnlyList<Tenure> PrimeMinisters { get; } =
    [
        new("Michel Debré", new(1959, 1, 8), new(1962, 4, 14)),
        new("Georges Pompidou", new(1962, 4, 14), new(1968, 7, 10)),
        new("Maurice Couve de Murville", new(1968, 7, 10), new(1969, 6, 20)),
        new("Jacques Chaban-Delmas", new(1969, 6, 20), new(1972, 7, 5)),
        new("Pierre Messmer", new(1972, 7, 5), new(1974, 5, 27)),
        new("Jacques Chirac", new(1974, 5, 27), new(1976, 8, 25)),
        new("Raymond Barre", new(1976, 8, 25), new(1981, 5, 21)),
        new("Pierre Mauroy", new(1981, 5, 21), new(1984, 7, 17)),
        new("Laurent Fabius", new(1984, 7, 17), new(1986, 3, 20)),
        new("Jacques Chirac", new(1986, 3, 20), new(1988, 5, 10), "Première cohabitation"),
        new("Michel Rocard", new(1988, 5, 10), new(1991, 5, 15)),
        new("Édith Cresson", new(1991, 5, 15), new(1992, 4, 2), "Première femme Première ministre"),
        new("Pierre Bérégovoy", new(1992, 4, 2), new(1993, 3, 29)),
        new("Édouard Balladur", new(1993, 3, 29), new(1995, 5, 17), "Deuxième cohabitation"),
        new("Alain Juppé", new(1995, 5, 17), new(1997, 6, 2)),
        new("Lionel Jospin", new(1997, 6, 2), new(2002, 5, 6), "Troisième cohabitation"),
        new("Jean-Pierre Raffarin", new(2002, 5, 6), new(2005, 5, 31)),
        new("Dominique de Villepin", new(2005, 5, 31), new(2007, 5, 17)),
        new("François Fillon", new(2007, 5, 17), new(2012, 5, 15)),
        new("Jean-Marc Ayrault", new(2012, 5, 15), new(2014, 3, 31)),
        new("Manuel Valls", new(2014, 3, 31), new(2016, 12, 6)),
        new("Bernard Cazeneuve", new(2016, 12, 6), new(2017, 5, 15)),
        new("Édouard Philippe", new(2017, 5, 15), new(2020, 7, 3)),
        new("Jean Castex", new(2020, 7, 3), new(2022, 5, 16)),
        new("Élisabeth Borne", new(2022, 5, 16), new(2024, 1, 9)),
        new("Gabriel Attal", new(2024, 1, 9), new(2024, 9, 5), "Plus jeune Premier ministre de la Ve République"),
        new("Michel Barnier", new(2024, 9, 5), new(2024, 12, 13), "Renversé par une motion de censure"),
        new("François Bayrou", new(2024, 12, 13), new(2025, 9, 9)),
        new("Sébastien Lecornu", new(2025, 9, 9), null),
    ];

    public static IReadOnlyList<Tenure> Cohabitations { get; } =
    [
        new("Mitterrand – Chirac", new(1986, 3, 20), new(1988, 5, 10)),
        new("Mitterrand – Balladur", new(1993, 3, 29), new(1995, 5, 17)),
        new("Chirac – Jospin", new(1997, 6, 2), new(2002, 5, 6)),
    ];

    public const string Dissolution = "Dissolution";
    public const string Referendum = "Référendum";
    public const string Censure = "Censure";
    public const string Revision = "Révision";

    public static IReadOnlyList<(string Kind, string Icon, string Color)> Kinds { get; } =
    [
        (Dissolution, Icons.Material.Filled.PowerSettingsNew, "#7b4fc9"),
        (Referendum, Icons.Material.Filled.HowToVote, "#c9a227"),
        (Censure, Icons.Material.Filled.PanTool, "#eb6834"),
        (Revision, Icons.Material.Filled.Build, "#2e8b7a"),
    ];

    public static IReadOnlyList<RepublicEvent> Events { get; } =
    [
        new(new(1961, 1, 8), Referendum, "Autodétermination de l'Algérie", "Les Français approuvent la politique d'autodétermination en Algérie."),
        new(new(1962, 4, 8), Referendum, "Accords d'Évian", "Approbation des accords d'Évian, qui mettent fin à la guerre d'Algérie."),
        new(new(1962, 10, 5), Censure, "Gouvernement Pompidou censuré", "Première et, pendant 62 ans, seule motion de censure adoptée."),
        new(new(1962, 10, 9), Dissolution, "Dissolution de 1962", "Charles de Gaulle répond à la censure en dissolvant l'Assemblée."),
        new(new(1962, 10, 28), Referendum, "Élection du président au suffrage direct", "Le oui l'emporte : le président sera élu directement par les Français."),
        new(new(1968, 5, 30), Dissolution, "Dissolution de 1968", "En pleine crise de Mai 68 ; les gaullistes remportent une large majorité."),
        new(new(1969, 4, 27), Referendum, "Régions et Sénat", "Le non l'emporte ; Charles de Gaulle démissionne le lendemain."),
        new(new(1972, 4, 23), Referendum, "Élargissement de la CEE", "Approbation de l'entrée du Royaume-Uni, de l'Irlande et du Danemark."),
        new(new(1974, 10, 29), Revision, "Saisine par 60 parlementaires", "60 députés ou 60 sénateurs peuvent saisir le Conseil constitutionnel."),
        new(new(1981, 5, 22), Dissolution, "Dissolution de 1981", "François Mitterrand, tout juste élu, obtient une majorité de gauche."),
        new(new(1988, 5, 14), Dissolution, "Dissolution de 1988", "Après sa réélection, François Mitterrand cherche une nouvelle majorité."),
        new(new(1988, 11, 6), Referendum, "Nouvelle-Calédonie", "Approbation des accords de Matignon."),
        new(new(1992, 9, 20), Referendum, "Traité de Maastricht", "Approuvé de justesse, avec un peu plus de 51 % de oui."),
        new(new(1997, 4, 21), Dissolution, "Dissolution de 1997", "Jacques Chirac dissout ; la gauche gagne et la cohabitation commence."),
        new(new(2000, 9, 24), Referendum, "Quinquennat", "Le mandat présidentiel passe de sept à cinq ans."),
        new(new(2005, 5, 29), Referendum, "Traité constitutionnel européen", "Le non l'emporte : dernier référendum national à ce jour."),
        new(new(2008, 7, 23), Revision, "Grande révision de 2008", "QPC, Défenseur des droits, limitation du 49.3 et des mandats présidentiels."),
        new(new(2024, 3, 8), Revision, "Liberté de recourir à l'IVG", "Inscrite dans la Constitution par le Congrès réuni à Versailles."),
        new(new(2024, 6, 9), Dissolution, "Dissolution de 2024", "Au soir des élections européennes ; aucune majorité absolue ne sort des urnes."),
        new(new(2024, 12, 4), Censure, "Gouvernement Barnier censuré", "Deuxième motion de censure adoptée sous la Ve République."),
    ];

    /// <summary>Position d'une date sur la frise, en pourcentage de sa largeur.</summary>
    public static double Position(DateOnly date)
    {
        var d = date < Start ? Start : date > End ? End : date;
        return (d.DayNumber - Start.DayNumber) * 100.0 / (End.DayNumber - Start.DayNumber);
    }

    /// <summary>Fin effective d'un mandat pour l'affichage (aujourd'hui s'il est en cours).</summary>
    public static DateOnly EndOf(Tenure t) => t.To ?? DateOnly.FromDateTime(DateTime.Today);

    /// <summary>« 1959 – 1969 », « depuis 2017 ».</summary>
    public static string Period(Tenure t) => t.To is { } to ? $"{t.From.Year} – {to.Year}" : $"depuis {t.From.Year}";
}
