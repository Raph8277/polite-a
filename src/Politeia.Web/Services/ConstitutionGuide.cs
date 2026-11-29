using MudBlazor;

namespace Politeia.Web.Services;

/// <summary>Une famille de titres de la Constitution, avec sa couleur dans « l'édifice ».</summary>
public sealed record ConstitutionFamily(string Name, string Color);

/// <summary>Un article clé, résumé.</summary>
public sealed record KeyArticle(string Article, string Text);

/// <summary>Un titre de la Constitution : son numéro, ses articles, un résumé et le mot de Plito.</summary>
public sealed record ConstitutionTitle(
    string Number, string Name, string Articles, ConstitutionFamily Family, string Icon,
    string Summary, IReadOnlyList<KeyArticle> Key, string Plito);

/// <summary>
/// La Constitution du 4 octobre 1958, présentée titre par titre. Vulgarisation : résumés, et non texte officiel
/// (celui-ci est sur Légifrance, voir <see cref="SourceUrl"/>).
/// </summary>
public static class ConstitutionGuide
{
    public const string SourceUrl = "https://www.legifrance.gouv.fr/loda/id/JORFTEXT000000571356/";

    public static readonly ConstitutionFamily Souverainete = new("Principes", "#1f4e9c");
    public static readonly ConstitutionFamily Executif = new("Exécutif", "#c8102e");
    public static readonly ConstitutionFamily Parlement = new("Parlement", "#2e8b7a");
    public static readonly ConstitutionFamily Justice = new("Contrôle et justice", "#7b4fc9");
    public static readonly ConstitutionFamily Territoires = new("Territoires et monde", "#c9a227");
    public static readonly ConstitutionFamily Revision = new("Révision", "#eb6834");

    public static IReadOnlyList<ConstitutionFamily> Families { get; } = [Souverainete, Executif, Parlement, Justice, Territoires, Revision];

    /// <summary>Le fronton de l'édifice : le préambule et l'article premier.</summary>
    public static IReadOnlyList<KeyArticle> Preamble { get; } =
    [
        new("Préambule", "Le peuple français proclame son attachement aux droits de l'homme et aux principes de la souveraineté nationale définis par la Déclaration de 1789, confirmée et complétée par le préambule de la Constitution de 1946, ainsi qu'aux droits et devoirs de la Charte de l'environnement de 2004."),
        new("Art. 1er", "La France est une République indivisible, laïque, démocratique et sociale. Elle assure l'égalité devant la loi de tous les citoyens sans distinction d'origine, de race ou de religion, et respecte toutes les croyances."),
    ];

    /// <summary>Les trois textes auxquels renvoie le préambule : les « piliers » de l'édifice.</summary>
    public static IReadOnlyList<(string Year, string Name)> Pillars { get; } =
        [("1789", "Déclaration des droits de l'homme et du citoyen"), ("1946", "Préambule de la Constitution de 1946"), ("2004", "Charte de l'environnement")];

    public static IReadOnlyList<ConstitutionTitle> Titles { get; } =
    [
        new("I", "De la souveraineté", "Art. 2 à 4", Souverainete, Icons.Material.Filled.Flag,
            "Les symboles de la République et la source du pouvoir : le peuple.",
            [
                new("Art. 2", "Langue : le français. Emblème : le drapeau bleu, blanc, rouge. Hymne : La Marseillaise. Devise : « Liberté, Égalité, Fraternité ». Principe : gouvernement du peuple, par le peuple et pour le peuple."),
                new("Art. 3", "La souveraineté nationale appartient au peuple, qui l'exerce par ses représentants et par le référendum. Le suffrage est universel, égal et secret."),
                new("Art. 4", "Les partis politiques concourent à l'expression du suffrage et respectent la démocratie."),
            ],
            "Drapeau, hymne, devise : tout est écrit noir sur blanc dans l'article 2 !"),
        new("II", "Le Président de la République", "Art. 5 à 19", Executif, Icons.Material.Filled.AccountBalance,
            "Le chef de l'État : arbitre des institutions et garant de l'indépendance nationale.",
            [
                new("Art. 5", "Il veille au respect de la Constitution et assure, par son arbitrage, le fonctionnement régulier des pouvoirs publics."),
                new("Art. 6", "Élu pour cinq ans au suffrage universel direct ; nul ne peut exercer plus de deux mandats consécutifs."),
                new("Art. 8", "Il nomme le Premier ministre et, sur sa proposition, les ministres."),
                new("Art. 12", "Il peut dissoudre l'Assemblée nationale."),
                new("Art. 16", "En cas de menace grave et immédiate, il peut exercer des pouvoirs exceptionnels."),
            ],
            "Le titre le plus long sur l'exécutif : la Ve République a voulu un président fort."),
        new("III", "Le Gouvernement", "Art. 20 à 23", Executif, Icons.Material.Filled.Groups,
            "Le Premier ministre et les ministres, qui gouvernent au quotidien.",
            [
                new("Art. 20", "Le Gouvernement détermine et conduit la politique de la Nation ; il dispose de l'administration et de la force armée. Il est responsable devant le Parlement."),
                new("Art. 21", "Le Premier ministre dirige l'action du Gouvernement."),
                new("Art. 23", "On ne peut pas être à la fois ministre et parlementaire."),
            ],
            "Un ministre élu député doit laisser son siège à son suppléant."),
        new("IV", "Le Parlement", "Art. 24 à 33", Parlement, Icons.Material.Filled.HowToVote,
            "L'Assemblée nationale et le Sénat, qui votent la loi et contrôlent le Gouvernement.",
            [
                new("Art. 24", "Le Parlement vote la loi, contrôle l'action du Gouvernement et évalue les politiques publiques. Au plus 577 députés et 348 sénateurs."),
                new("Art. 26", "Les parlementaires ne peuvent être poursuivis pour les opinions ou votes émis dans l'exercice de leurs fonctions."),
            ],
            "577 députés, 348 sénateurs : les plafonds sont gravés dans la Constitution."),
        new("V", "Des rapports entre le Parlement et le Gouvernement", "Art. 34 à 51-2", Parlement, Icons.Material.Filled.CompareArrows,
            "Qui fait la loi, comment elle est votée, et comment le Gouvernement engage sa responsabilité.",
            [
                new("Art. 34", "Le domaine de la loi : droits civiques, crimes et délits, impôts, élections…"),
                new("Art. 37", "Ce qui n'est pas du domaine de la loi relève du règlement (les décrets)."),
                new("Art. 38", "Les ordonnances, sur habilitation du Parlement."),
                new("Art. 45", "La navette entre les deux assemblées, puis la commission mixte paritaire."),
                new("Art. 49", "Question de confiance, motion de censure et 49.3."),
            ],
            "C'est ici que se cachent la navette, les ordonnances et le fameux 49.3 !"),
        new("VI", "Des traités et accords internationaux", "Art. 52 à 55", Territoires, Icons.Material.Filled.Public,
            "Comment la France s'engage avec les autres États.",
            [
                new("Art. 52", "Le président de la République négocie et ratifie les traités."),
                new("Art. 53", "Certains traités (paix, commerce, finances…) ne peuvent être ratifiés qu'en vertu d'une loi."),
                new("Art. 55", "Les traités régulièrement ratifiés ont une autorité supérieure à celle des lois."),
            ],
            "Un traité ratifié passe devant la loi : c'est l'article 55."),
        new("VII", "Le Conseil constitutionnel", "Art. 56 à 63", Justice, Icons.Material.Filled.Gavel,
            "Le gardien de la Constitution, qui contrôle les lois et les élections nationales.",
            [
                new("Art. 56", "Neuf membres nommés pour neuf ans, renouvelés par tiers ; les anciens présidents de la République en sont membres de droit."),
                new("Art. 61", "Il contrôle la conformité des lois à la Constitution avant leur promulgation, saisi notamment par 60 députés ou 60 sénateurs."),
                new("Art. 61-1", "La question prioritaire de constitutionnalité : lors d'un procès, chacun peut contester une loi déjà en vigueur."),
                new("Art. 62", "Ses décisions s'imposent à tous et ne sont susceptibles d'aucun recours."),
            ],
            "Depuis 2010, n'importe quel justiciable peut le faire saisir grâce à la QPC."),
        new("VIII", "De l'autorité judiciaire", "Art. 64 à 66-1", Justice, Icons.Material.Filled.Balance,
            "L'indépendance des juges et la protection de la liberté individuelle.",
            [
                new("Art. 64", "Le président de la République est garant de l'indépendance de l'autorité judiciaire, assisté du Conseil supérieur de la magistrature."),
                new("Art. 66", "Nul ne peut être arbitrairement détenu ; l'autorité judiciaire est gardienne de la liberté individuelle."),
                new("Art. 66-1", "Nul ne peut être condamné à la peine de mort."),
            ],
            "L'abolition de la peine de mort est inscrite dans la Constitution depuis 2007."),
        new("IX", "La Haute Cour", "Art. 67 et 68", Justice, Icons.Material.Filled.Shield,
            "Le statut du président de la République pendant son mandat.",
            [
                new("Art. 67", "Le président n'est pas responsable des actes accomplis en cette qualité ; il ne peut être poursuivi pendant son mandat."),
                new("Art. 68", "Il peut être destitué par le Parlement réuni en Haute Cour, à la majorité des deux tiers, en cas de manquement à ses devoirs manifestement incompatible avec son mandat."),
            ],
            "Destituer un président ? Possible, mais il faut les deux tiers du Parlement."),
        new("X", "De la responsabilité pénale des membres du Gouvernement", "Art. 68-1 à 68-3", Justice, Icons.Material.Filled.PersonSearch,
            "Les ministres jugés pour les infractions commises dans leurs fonctions.",
            [
                new("Art. 68-1", "Ils sont jugés par la Cour de justice de la République, composée de parlementaires et de magistrats."),
            ],
            "Un ministre n'est pas au-dessus des lois : une cour spéciale le juge."),
        new("XI", "Le Conseil économique, social et environnemental", "Art. 69 à 71", Parlement, Icons.Material.Filled.Diversity3,
            "L'assemblée de la société civile, consultée sur les grands projets.",
            [
                new("Art. 69", "Il donne son avis sur les projets de loi et peut être saisi par voie de pétition."),
            ],
            "Syndicats, associations, entreprises… la troisième assemblée de la République."),
        new("XI bis", "Le Défenseur des droits", "Art. 71-1", Justice, Icons.Material.Filled.SupportAgent,
            "Une autorité indépendante à laquelle chacun peut s'adresser.",
            [
                new("Art. 71-1", "Il veille au respect des droits et libertés par les administrations et services publics ; toute personne peut le saisir."),
            ],
            "Un « bis » ajouté en 2008 : la Constitution sait se faire de la place !"),
        new("XII", "Des collectivités territoriales", "Art. 72 à 75-1", Territoires, Icons.Material.Filled.Map,
            "Communes, départements, régions et outre-mer.",
            [
                new("Art. 72", "Les collectivités territoriales s'administrent librement par des conseils élus."),
                new("Art. 73 et 74", "Le statut des départements, régions et collectivités d'outre-mer."),
                new("Art. 75-1", "Les langues régionales appartiennent au patrimoine de la France."),
            ],
            "Depuis 2003, l'article premier dit aussi que l'organisation de la République est décentralisée."),
        new("XIII", "Dispositions transitoires relatives à la Nouvelle-Calédonie", "Art. 76 et 77", Territoires, Icons.Material.Filled.Landscape,
            "Le processus prévu par l'accord de Nouméa.",
            [
                new("Art. 76 et 77", "Ils organisent les consultations et le transfert progressif de compétences prévus par l'accord de Nouméa de 1998."),
            ],
            "Un titre entier consacré à un seul territoire : un cas unique."),
        new("XIV", "De la francophonie et des accords d'association", "Art. 87 et 88", Territoires, Icons.Material.Filled.Translate,
            "Les liens avec les pays qui partagent la langue française.",
            [
                new("Art. 87", "La République participe au développement de la solidarité entre les États et les peuples ayant le français en partage."),
            ],
            "Le français nous relie à des millions de personnes dans le monde."),
        new("XV", "De l'Union européenne", "Art. 88-1 à 88-7", Territoires, Icons.Material.Filled.Euro,
            "La participation de la France à l'Union européenne.",
            [
                new("Art. 88-1", "La République participe à l'Union européenne, constituée d'États qui exercent en commun certaines de leurs compétences."),
                new("Art. 88-5", "L'adhésion d'un nouvel État à l'Union est en principe soumise à référendum."),
            ],
            "L'Europe a son propre titre, ajouté au moment du traité de Maastricht en 1992."),
        new("XVI", "De la révision", "Art. 89", Revision, Icons.Material.Filled.Build,
            "Comment on modifie la Constitution elle-même.",
            [
                new("Art. 89", "L'initiative appartient au président (sur proposition du Premier ministre) et aux parlementaires. Le texte, voté dans les mêmes termes par les deux assemblées, est approuvé par référendum ou par le Congrès à la majorité des trois cinquièmes."),
                new("Art. 89, dernier al.", "La forme républicaine du Gouvernement ne peut faire l'objet d'une révision."),
            ],
            "On peut tout réviser… sauf la République elle-même !"),
    ];

    /// <summary>Le jeu « Qui fait quoi ? ».</summary>
    private static readonly GameChoice President = new(null, "Le président de la République", Icons.Material.Filled.WorkspacePremium);
    private static readonly GameChoice Gouvernement = new(null, "Le Gouvernement", Icons.Material.Filled.Groups);
    private static readonly GameChoice Parl = new(null, "Le Parlement", Icons.Material.Filled.HowToVote);
    private static readonly GameChoice Assemblee = new(null, "L'Assemblée nationale", Icons.Material.Filled.Groups2);
    private static readonly GameChoice Conseil = new(null, "Le Conseil constitutionnel", Icons.Material.Filled.Gavel);
    private static readonly GameChoice Peuple = new(null, "Le peuple", Icons.Material.Filled.Diversity3);
    private static readonly GameChoice Justiciable = new(null, "Toute personne lors d'un procès", Icons.Material.Filled.Person);
    private static readonly GameChoice Senat = new(null, "Le Sénat", Icons.Material.Filled.Museum);

    public static IReadOnlyList<GameRound> WhoDoesWhat { get; } =
    [
        new("Qui nomme le Premier ministre ?", [Parl, President, Peuple], 1,
            "Le président de la République nomme le Premier ministre (article 8)."),
        new("Qui vote la loi ?", [Gouvernement, Conseil, Parl], 2,
            "Le Parlement vote la loi, contrôle le Gouvernement et évalue les politiques publiques (article 24)."),
        new("Qui détermine et conduit la politique de la Nation ?", [Gouvernement, Conseil, Assemblee], 0,
            "C'est le Gouvernement (article 20), sous la direction du Premier ministre."),
        new("Qui peut renverser le Gouvernement en votant une motion de censure ?", [Senat, Assemblee, President], 1,
            "Seule l'Assemblée nationale le peut (articles 49 et 50) ; le Sénat, lui, ne peut pas être dissous."),
        new("Qui vérifie qu'une loi respecte la Constitution ?", [Conseil, Parl, Gouvernement], 0,
            "Le Conseil constitutionnel (article 61) ; ses décisions s'imposent à tous."),
        new("Qui peut dissoudre l'Assemblée nationale ?", [Gouvernement, Senat, President], 2,
            "Le président de la République, après consultation du Premier ministre et des présidents des assemblées (article 12)."),
        new("À qui appartient la souveraineté nationale ?", [President, Peuple, Parl], 1,
            "Au peuple, qui l'exerce par ses représentants et par la voie du référendum (article 3)."),
        new("Qui peut contester une loi déjà en vigueur devant le Conseil constitutionnel ?", [Justiciable, Peuple, Senat], 0,
            "Toute personne partie à un procès, grâce à la question prioritaire de constitutionnalité (article 61-1), depuis 2010."),
    ];
}
