using MudBlazor;

namespace Politeia.Web.Services;

/// <summary>Un article de la Déclaration de 1789 : texte original, titre court et version « en clair » de Plito.</summary>
public sealed record DdhcArticle(int Number, string Title, string Text, string Plain, string Icon)
{
    /// <summary>« Article premier », « Article 2 »… comme dans le texte officiel.</summary>
    public string Label => Number == 1 ? "Article premier" : $"Article {Number}";
}

/// <summary>Une situation de la vie courante, et l'article de la Déclaration qui y répond.</summary>
public sealed record DdhcSituation(string Text, int Answer, IReadOnlyList<int> Choices, string Explanation);

/// <summary>
/// La Déclaration des droits de l'homme et du citoyen du 26 août 1789.
/// Texte : domaine public ; présentation et repères historiques d'après le site de la présidence de la République.
/// </summary>
public static class Ddhc
{
    public const string SourceUrl = "https://www.elysee.fr/la-presidence/la-declaration-des-droits-de-l-homme-et-du-citoyen";

    public const string PreambleExcerpt =
        "Les représentants du peuple français, constitués en Assemblée nationale, considérant que l'ignorance, l'oubli ou le mépris " +
        "des droits de l'homme sont les seules causes des malheurs publics et de la corruption des gouvernements, ont résolu d'exposer, " +
        "dans une déclaration solennelle, les droits naturels, inaliénables et sacrés de l'homme…";

    public static IReadOnlyList<DdhcArticle> Articles { get; } =
    [
        new(1, "Libres et égaux",
            "Les hommes naissent et demeurent libres et égaux en droits. Les distinctions sociales ne peuvent être fondées que sur l'utilité commune.",
            "Personne ne naît au-dessus des autres : fini les privilèges de naissance !", Icons.Material.Filled.Diversity3),
        new(2, "Les droits naturels",
            "Le but de toute association politique est la conservation des droits naturels et imprescriptibles de l'homme. Ces droits sont la liberté, la propriété, la sûreté, et la résistance à l'oppression.",
            "Un État existe pour protéger quatre droits : liberté, propriété, sûreté et résistance à l'oppression.", Icons.Material.Filled.Shield),
        new(3, "La souveraineté nationale",
            "Le principe de toute souveraineté réside essentiellement dans la Nation. Nul corps, nul individu ne peut exercer d'autorité qui n'en émane expressément.",
            "Le pouvoir appartient à la Nation, plus au roi.", Icons.Material.Filled.Flag),
        new(4, "La liberté et ses limites",
            "La liberté consiste à pouvoir faire tout ce qui ne nuit pas à autrui : ainsi, l'exercice des droits naturels de chaque homme n'a de bornes que celles qui assurent aux autres membres de la société la jouissance de ces mêmes droits. Ces bornes ne peuvent être déterminées que par la loi.",
            "Ma liberté s'arrête là où commence celle des autres.", Icons.Material.Filled.Handshake),
        new(5, "Ce que la loi peut interdire",
            "La loi n'a le droit de défendre que les actions nuisibles à la société. Tout ce qui n'est pas défendu par la loi ne peut être empêché, et nul ne peut être contraint à faire ce qu'elle n'ordonne pas.",
            "Ce qui n'est pas interdit par la loi est permis.", Icons.Material.Filled.DoNotDisturbOff),
        new(6, "La loi, volonté générale",
            "La loi est l'expression de la volonté générale. Tous les citoyens ont droit de concourir personnellement, ou par leurs représentants, à sa formation. Elle doit être la même pour tous, soit qu'elle protège, soit qu'elle punisse. Tous les citoyens étant égaux à ses yeux sont également admissibles à toutes dignités, places et emplois publics, selon leur capacité, et sans autre distinction que celle de leurs vertus et de leurs talents.",
            "La même loi pour tous, et les emplois publics ouverts à chacun selon ses talents.", Icons.Material.Filled.Gavel),
        new(7, "Pas d'arrestation arbitraire",
            "Nul homme ne peut être accusé, arrêté ni détenu que dans les cas déterminés par la loi, et selon les formes qu'elle a prescrites. Ceux qui sollicitent, expédient, exécutent ou font exécuter des ordres arbitraires, doivent être punis ; mais tout citoyen appelé ou saisi en vertu de la loi doit obéir à l'instant : il se rend coupable par la résistance.",
            "On ne peut être arrêté que dans les cas prévus par la loi : adieu les lettres de cachet !", Icons.Material.Filled.Lock),
        new(8, "Des peines nécessaires",
            "La loi ne doit établir que des peines strictement et évidemment nécessaires, et nul ne peut être puni qu'en vertu d'une loi établie et promulguée antérieurement au délit, et légalement appliquée.",
            "Pas de punition sans loi votée avant les faits, et pas de peine excessive.", Icons.Material.Filled.Balance),
        new(9, "La présomption d'innocence",
            "Tout homme étant présumé innocent jusqu'à ce qu'il ait été déclaré coupable, s'il est jugé indispensable de l'arrêter, toute rigueur qui ne serait pas nécessaire pour s'assurer de sa personne doit être sévèrement réprimée par la loi.",
            "Innocent tant que la justice n'a pas dit le contraire.", Icons.Material.Filled.VerifiedUser),
        new(10, "La liberté d'opinion",
            "Nul ne doit être inquiété pour ses opinions, même religieuses, pourvu que leur manifestation ne trouble pas l'ordre public établi par la loi.",
            "Chacun pense et croit ce qu'il veut, tant qu'il respecte l'ordre public.", Icons.Material.Filled.Psychology),
        new(11, "La liberté d'expression",
            "La libre communication des pensées et des opinions est un des droits les plus précieux de l'homme : tout citoyen peut donc parler, écrire, imprimer librement, sauf à répondre de l'abus de cette liberté dans les cas déterminés par la loi.",
            "Parler, écrire, publier librement… en répondant de ses abus devant la loi.", Icons.Material.Filled.Campaign),
        new(12, "La force publique",
            "La garantie des droits de l'homme et du citoyen nécessite une force publique : cette force est donc instituée pour l'avantage de tous, et non pour l'utilité particulière de ceux auxquels elle est confiée.",
            "La police et l'armée sont au service de tous, pas de ceux qui les commandent.", Icons.Material.Filled.LocalPolice),
        new(13, "L'impôt partagé",
            "Pour l'entretien de la force publique, et pour les dépenses d'administration, une contribution commune est indispensable : elle doit être également répartie entre tous les citoyens, en raison de leurs facultés.",
            "Tout le monde contribue, chacun selon ses moyens.", Icons.Material.Filled.Savings),
        new(14, "Consentir à l'impôt",
            "Tous les citoyens ont le droit de constater, par eux-mêmes ou par leurs représentants, la nécessité de la contribution publique, de la consentir librement, d'en suivre l'emploi, et d'en déterminer la quotité, l'assiette, le recouvrement et la durée.",
            "Les impôts sont décidés par les citoyens ou leurs représentants, qui peuvent suivre leur usage.", Icons.Material.Filled.ReceiptLong),
        new(15, "Rendre des comptes",
            "La société a le droit de demander compte à tout agent public de son administration.",
            "Ceux qui gèrent l'argent et les affaires publiques doivent des comptes aux citoyens.", Icons.Material.Filled.FactCheck),
        new(16, "La séparation des pouvoirs",
            "Toute société dans laquelle la garantie des droits n'est pas assurée, ni la séparation des pouvoirs déterminée, n'a point de Constitution.",
            "Sans droits garantis ni pouvoirs séparés, pas de vraie Constitution.", Icons.Material.Filled.AccountTree),
        new(17, "Le droit de propriété",
            "La propriété étant un droit inviolable et sacré, nul ne peut en être privé, si ce n'est lorsque la nécessité publique, légalement constatée, l'exige évidemment, et sous la condition d'une juste et préalable indemnité.",
            "On ne peut vous prendre votre bien que pour l'intérêt public, et contre une juste indemnité versée d'avance.", Icons.Material.Filled.Home),
    ];

    public static DdhcArticle Article(int number) => Articles[number - 1];

    /// <summary>Les situations, sous forme de manches pour le jeu.</summary>
    public static IReadOnlyList<GameRound> Rounds => [.. Situations.Select(s => new GameRound(
        s.Text,
        [.. s.Choices.Select(n => new GameChoice(n == 1 ? "1er" : n.ToString(), Article(n).Title, Article(n).Icon))],
        s.Choices.ToList().IndexOf(s.Answer),
        s.Explanation))];

    public static IReadOnlyList<DdhcSituation> Situations { get; } =
    [
        new("Un journal publie une tribune très critique contre le Gouvernement. Peut-on l'interdire pour cette seule raison ?", 11, [17, 11, 13],
            "Non : la libre communication des pensées est « un des droits les plus précieux de l'homme ». L'auteur ne répond que des abus prévus par la loi (diffamation, par exemple)."),
        new("Une personne est soupçonnée d'un vol. Avant son procès, comment doit-elle être considérée ?", 9, [9, 15, 3],
            "Comme innocente : c'est la présomption d'innocence, jusqu'à ce qu'un tribunal la déclare coupable."),
        new("Une nouvelle loi punit un geste qui était permis l'an dernier. Peut-on punir quelqu'un qui l'a fait à l'époque ?", 8, [6, 12, 8],
            "Non : on ne peut être puni qu'en vertu d'une loi « promulguée antérieurement au délit ». C'est la non-rétroactivité de la loi pénale."),
        new("La commune veut construire une école sur votre terrain. Peut-elle le prendre sans rien vous verser ?", 17, [4, 17, 10],
            "Non : l'expropriation n'est possible que pour une nécessité publique, et contre une juste indemnité versée au préalable."),
        new("Qui peut décider de créer un nouvel impôt ?", 14, [14, 2, 7],
            "Les citoyens ou leurs représentants : c'est le consentement à l'impôt. Aujourd'hui, c'est le Parlement qui le vote."),
        new("Un voisin pratique une religion différente de la vôtre. Peut-il être inquiété pour cela ?", 10, [1, 16, 10],
            "Non : nul ne doit être inquiété pour ses opinions, même religieuses, tant qu'il ne trouble pas l'ordre public."),
        new("Un élu a géré le budget de la ville. Les citoyens peuvent-ils lui demander des comptes ?", 15, [5, 3, 15],
            "Oui : « la société a le droit de demander compte à tout agent public de son administration »."),
        new("Un dirigeant voudrait faire la loi, l'appliquer et juger lui-même les conflits. Qu'en dit la Déclaration ?", 16, [16, 12, 9],
            "Sans séparation des pouvoirs, une société « n'a point de Constitution »."),
    ];
}
