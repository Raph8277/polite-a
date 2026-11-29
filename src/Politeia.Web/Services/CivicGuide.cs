using MudBlazor;

namespace Politeia.Web.Services;

/// <summary>Petite animation illustrant une étape d'un parcours (voir GuideVisual.razor).</summary>
public enum GuideVisualKind
{
    None,
    /// <summary>Un texte fait des allers-retours entre l'Assemblée et le Sénat.</summary>
    Navette,
    /// <summary>Un bulletin tombe dans l'urne.</summary>
    Urne,
    /// <summary>Une jauge se remplit jusqu'au seuil de la majorité absolue.</summary>
    Majorite,
    /// <summary>Les sièges de l'Assemblée apparaissent un à un.</summary>
    HemicyclePlein,
    /// <summary>Les sièges de l'Assemblée s'éteignent (dissolution).</summary>
    HemicycleVide,
    /// <summary>Les deux moitiés du Sénat sont renouvelées tour à tour.</summary>
    SenatMoitie,
    /// <summary>Un compteur monte jusqu'à 500 parrainages.</summary>
    Compteur,
    /// <summary>La balance de la justice constitutionnelle.</summary>
    Balance,
    /// <summary>Le tampon de la promulgation.</summary>
    Tampon,
    /// <summary>Une frise de 40 jours, avec la fenêtre des 20 à 40 jours.</summary>
    Delai,
    /// <summary>Un chronomètre qui égrène un délai (la légende donne la durée, ex. « 24 h »).</summary>
    Chrono,
    /// <summary>Un parchemin se déroule et une plume y écrit des lignes.</summary>
    Parchemin
}

/// <summary>Un lieu ou un moment du parcours, représenté sur la carte.</summary>
public sealed record GuideStation(string Label, string Icon);

/// <summary>Une étape : ce qui se passe, où l'on est sur la carte, et le mot de Plito.</summary>
public sealed record GuideStep(
    string Title, string Text, int Station, PlitoPose Pose, string Plito,
    string? Article = null, GuideVisualKind Visual = GuideVisualKind.None, string? VisualCaption = null);

/// <summary>Une question du quiz de fin de parcours.</summary>
public sealed record QuizQuestion(string Question, IReadOnlyList<string> Choices, int Answer, string Explanation);

/// <summary>Un parcours du guide civique : une démarche racontée étape par étape, puis un quiz.</summary>
public sealed record GuideJourney(
    string Id, string Title, string Teaser, PlitoPose Pose, string Accent, string TokenIcon,
    IReadOnlyList<GuideStation> Stations, IReadOnlyList<GuideStep> Steps, IReadOnlyList<QuizQuestion> Quiz,
    IReadOnlyList<Milestone>? Facts = null, string? FactsTitle = null);

/// <summary>Une famille de parcours du guide (« Voter », « Faire la loi »…).</summary>
public sealed record GuideCategory(string Name, string Teaser, string Icon, IReadOnlyList<GuideJourney> Journeys);

/// <summary>
/// Le guide civique de Plito : les grandes procédures de la Ve République racontées pas à pas.
/// Vulgarisation : chaque étape cite l'article de la Constitution ou du code électoral concerné.
/// </summary>
public static class CivicGuide
{
    private static readonly string[] YesNo = ["Oui", "Non"];

    public static readonly GuideJourney Law = new(
        "loi", "Le cycle de vie d'une loi",
        "De l'idée au Journal officiel : suivez un texte dans la navette entre l'Assemblée et le Sénat.",
        PlitoPose.Reflechit, "#1f4e9c", Icons.Material.Filled.Description,
        [
            new("L'idée", Icons.Material.Filled.Lightbulb),
            new("Assemblée", Icons.Material.Filled.Groups),
            new("Sénat", Icons.Material.Filled.AccountBalance),
            new("CMP", Icons.Material.Filled.Handshake),
            new("Conseil constit.", Icons.Material.Filled.Gavel),
            new("Élysée", Icons.Material.Filled.Edit),
            new("Journal officiel", Icons.Material.Filled.Newspaper),
        ],
        [
            new("L'initiative", InstitutionMemo.LawSteps[0].Text, 0, PlitoPose.Reflechit,
                "Projet de loi s'il vient du Gouvernement, proposition de loi s'il vient d'un parlementaire. Retenez bien ça !", "Art. 39"),
            new("L'examen en commission", InstitutionMemo.LawSteps[1].Text, 1, PlitoPose.BrasCroises,
                "C'est là que le gros du travail se fait, loin des caméras : auditions, amendements, compromis.", "Art. 42 et 43"),
            new("La séance publique", InstitutionMemo.LawSteps[2].Text, 1, PlitoPose.Salut,
                "Article par article, amendement par amendement… Certaines nuits de débat finissent au petit matin !", "Art. 44",
                GuideVisualKind.Majorite, "Le texte est adopté à la majorité des suffrages exprimés"),
            new("La navette", InstitutionMemo.LawSteps[3].Text, 2, PlitoPose.Court,
                "Le texte fait des allers-retours jusqu'à ce que les deux chambres votent exactement les mêmes mots.", "Art. 45",
                GuideVisualKind.Navette),
            new("La commission mixte paritaire", InstitutionMemo.LawSteps[4].Text, 3, PlitoPose.Pouce,
                "Sept députés, sept sénateurs, une seule table : on cherche le compromis.", "Art. 45"),
            new("Le dernier mot", InstitutionMemo.LawSteps[5].Text, 1, PlitoPose.PoingsHanches,
                "En cas de blocage, c'est l'Assemblée, élue directement par les citoyens, qui tranche. Le Sénat ne peut pas bloquer indéfiniment.", "Art. 45, al. 4"),
            new("Le contrôle de constitutionnalité", InstitutionMemo.LawSteps[6].Text, 4, PlitoPose.GardeAVous,
                "Neuf sages vérifient que la loi respecte la Constitution. S'ils censurent un article, il disparaît du texte.", "Art. 61",
                GuideVisualKind.Balance),
            new("La promulgation", InstitutionMemo.LawSteps[7].Text, 5, PlitoPose.Pouce,
                "Une signature du président de la République, et la loi existe officiellement.", "Art. 10",
                GuideVisualKind.Tampon, "Promulguée"),
            new("La publication et l'application", InstitutionMemo.LawSteps[8].Text, 6, PlitoPose.Saute,
                "Publiée au Journal officiel, la loi s'applique à tous. Il reste parfois à attendre les décrets d'application…"),
        ],
        [
            new("Qui dépose une « proposition de loi » ?",
                ["Un député ou un sénateur", "Le Gouvernement", "Le Conseil constitutionnel"], 0,
                "Une proposition de loi vient d'un parlementaire ; un projet de loi vient du Gouvernement."),
            new("Combien de membres compte une commission mixte paritaire ?",
                ["14 : sept députés et sept sénateurs", "10", "577"], 0,
                "Paritaire veut dire « à égalité » : autant de députés que de sénateurs."),
            new("En cas de désaccord persistant entre les deux chambres, qui a le dernier mot ?",
                ["Le Sénat", "L'Assemblée nationale, à la demande du Gouvernement", "Le président de la République"], 1,
                "Après l'échec de la CMP et une nouvelle lecture, le Gouvernement peut demander à l'Assemblée de statuer définitivement (art. 45)."),
            new("De combien de temps dispose le président de la République pour promulguer une loi ?",
                ["48 heures", "15 jours", "3 mois"], 1,
                "Quinze jours après sa transmission ; il peut une fois demander une nouvelle délibération (art. 10)."),
        ],
        [.. InstitutionMemo.LawVariants.Select(v => new Milestone(v.Title, v.Text))],
        "Les procédures particulières");

    public static readonly GuideJourney Presidential = new(
        "presidentielle", "L'élection présidentielle",
        "Parrainages, deux tours, proclamation : comment la France choisit son président tous les cinq ans.",
        PlitoPose.Salut, "#c8102e", Icons.Material.Filled.HowToVote,
        [
            new("Parrainages", Icons.Material.Filled.Edit),
            new("Liste officielle", Icons.Material.Filled.Gavel),
            new("Campagne", Icons.Material.Filled.Campaign),
            new("1er tour", Icons.Material.Filled.HowToVote),
            new("2nd tour", Icons.Material.Filled.HowToVote),
            new("Proclamation", Icons.Material.Filled.Verified),
            new("Élysée", Icons.Material.Filled.AccountBalance),
        ],
        [
            new("Réunir 500 parrainages",
                "Pour être candidat, il faut être Français, électeur, âgé d'au moins 18 ans, et recueillir au moins 500 « présentations » d'élus (maires, parlementaires, conseillers départementaux et régionaux…). Elles doivent venir d'au moins 30 départements ou collectivités d'outre-mer, sans dépasser un dixième dans un même département. Le nom des parrains est rendu public.",
                0, PlitoPose.Debout, "Il y a environ 42 000 élus habilités à parrainer, mais chacun ne peut parrainer qu'un seul candidat !",
                "Loi du 6 novembre 1962", GuideVisualKind.Compteur, "parrainages"),
            new("La liste officielle des candidats",
                "Le Conseil constitutionnel vérifie les parrainages et les déclarations des candidats, puis arrête et publie la liste officielle, au moins quinze jours avant le premier tour.",
                1, PlitoPose.GardeAVous, "Pas de parrainages valides, pas de bulletin de vote. C'est aussi simple que ça.", "Art. 58", GuideVisualKind.Balance),
            new("La campagne officielle",
                "Pendant la campagne officielle, les candidats bénéficient d'une stricte égalité de temps de parole à la radio et à la télévision, sous le contrôle de l'Arcom. Leurs dépenses sont plafonnées et leurs comptes vérifiés par la Commission nationale des comptes de campagne.",
                2, PlitoPose.Court, "Meetings, affiches, débats… et un chronomètre pour que chacun ait le même temps d'antenne."),
            new("Le premier tour",
                "Le président est élu au suffrage universel direct depuis la révision de 1962. Est élu dès le premier tour le candidat qui obtient la majorité absolue des suffrages exprimés, c'est-à-dire plus de la moitié.",
                3, PlitoPose.Reflechit, "Petit secret : sous la Ve République, aucun candidat n'a jamais été élu dès le premier tour.",
                "Art. 7", GuideVisualKind.Majorite, "Plus de 50 % des suffrages exprimés"),
            new("Le second tour",
                "Quatorze jours plus tard, seuls les deux candidats arrivés en tête (après d'éventuels retraits) peuvent se présenter. Celui qui obtient le plus de voix est élu.",
                4, PlitoPose.BrasCroises, "Deux bulletins, un seul gagnant : le second tour est un duel.", "Art. 7", GuideVisualKind.Urne),
            new("La proclamation des résultats",
                "Le ministère de l'Intérieur publie les résultats provisoires le soir même. Le Conseil constitutionnel examine les réclamations et proclame les résultats officiels.",
                5, PlitoPose.GardeAVous, "Le soir de l'élection, on connaît le gagnant ; quelques jours après, c'est officiel.", "Art. 58", GuideVisualKind.Balance),
            new("La prise de fonctions",
                "L'élection a lieu 20 à 35 jours avant la fin du mandat en cours. Le nouveau président est investi pour cinq ans (quinquennat, depuis le référendum de 2000) et ne peut exercer plus de deux mandats consécutifs (depuis 2008).",
                6, PlitoPose.Saute, "Passation des pouvoirs, codes nucléaires, et en route pour cinq ans !", "Art. 6 et 7"),
        ],
        [
            new("Combien de parrainages d'élus faut-il pour être candidat ?", ["100", "500", "10 000"], 1,
                "500 présentations d'élus, issues d'au moins 30 départements ou collectivités d'outre-mer."),
            new("Peut-on être élu dès le premier tour ?",
                ["Oui, avec plus de 50 % des suffrages exprimés", "Non, il y a toujours deux tours", "Oui, il suffit d'arriver en tête"], 0,
                "C'est possible avec la majorité absolue, mais cela n'est jamais arrivé sous la Ve République."),
            new("Combien de mandats consécutifs un président peut-il exercer ?", ["Un seul", "Deux", "Sans limite"], 1,
                "Deux mandats consécutifs au plus, depuis la révision constitutionnelle de 2008."),
            new("Qui proclame les résultats officiels ?", ["Le ministère de l'Intérieur", "Le Conseil constitutionnel", "Le Sénat"], 1,
                "L'Intérieur publie des résultats provisoires ; le Conseil constitutionnel proclame les résultats définitifs."),
        ]);

    public static readonly GuideJourney Legislative = new(
        "legislatives", "L'élection des députés",
        "577 circonscriptions, deux tours, des seuils à franchir : comment se compose l'Assemblée nationale.",
        PlitoPose.PoingsHanches, "#2a78d6", Icons.Material.Filled.HowToVote,
        [
            new("Circonscriptions", Icons.Material.Filled.Map),
            new("Candidatures", Icons.Material.Filled.Person),
            new("1er tour", Icons.Material.Filled.HowToVote),
            new("2nd tour", Icons.Material.Filled.HowToVote),
            new("Assemblée", Icons.Material.Filled.Groups),
            new("Gouvernement", Icons.Material.Filled.AccountBalance),
        ],
        [
            new("577 circonscriptions",
                "La France est découpée en 577 circonscriptions : 539 dans l'Hexagone, 27 en outre-mer et 11 pour les Français de l'étranger. Chacune élit un député pour cinq ans, sauf dissolution.",
                0, PlitoPose.Debout, "Un député par circonscription, mais chaque député représente toute la Nation.", "Art. 24", GuideVisualKind.HemicyclePlein),
            new("Les candidatures",
                "Tout électeur de 18 ans ou plus peut se présenter. Chaque candidat a un remplaçant, qui siège à sa place s'il devient ministre ou si son siège devient vacant. Les partis qui ne présentent pas autant de femmes que d'hommes voient leur financement public réduit.",
                1, PlitoPose.Salut, "Le remplaçant, c'est le joker du député : il prend le relais si besoin."),
            new("Le premier tour",
                "Est élu dès le premier tour le candidat qui obtient la majorité absolue des suffrages exprimés et au moins 25 % des électeurs inscrits.",
                2, PlitoPose.Reflechit, "Deux conditions à la fois : plus de la moitié des votants, et au moins un quart des inscrits. Avec une forte abstention, c'est difficile !",
                "Code électoral, art. L126", GuideVisualKind.Majorite, "Majorité absolue et 25 % des inscrits"),
            new("Le second tour",
                "Une semaine plus tard, peuvent se maintenir les candidats ayant obtenu au moins 12,5 % des électeurs inscrits (ou, à défaut, les deux premiers). Il peut donc y avoir des duels, des triangulaires, voire des quadrangulaires. Le candidat arrivé en tête est élu.",
                3, PlitoPose.BrasCroises, "Au second tour, il suffit d'arriver premier : c'est la majorité relative.", "Code électoral, art. L162", GuideVisualKind.Urne),
            new("La nouvelle Assemblée",
                "Les députés élisent leur président pour toute la législature et forment des groupes politiques (15 députés au moins). La majorité absolue est de 289 sièges.",
                4, PlitoPose.PoingsHanches, "Le grand jeu des chiffres commence : qui peut réunir 289 voix ?", null, GuideVisualKind.HemicyclePlein),
            new("Et le Gouvernement ?",
                "Le président de la République nomme le Premier ministre. Comme l'Assemblée peut renverser le Gouvernement, il choisit en pratique quelqu'un qu'une majorité de députés acceptera. Si cette majorité est opposée au président, c'est la cohabitation (1986, 1993, 1997).",
                5, PlitoPose.Pouce, "La couleur de l'Assemblée décide souvent de celle du Gouvernement.", "Art. 8 et 49"),
        ],
        [
            new("Combien de députés siègent à l'Assemblée nationale ?", ["348", "577", "925"], 1,
                "577 députés ; 348 est le nombre de sénateurs, et 925 le total du Parlement réuni en Congrès."),
            new("Quel seuil faut-il atteindre pour se maintenir au second tour ?",
                ["5 % des suffrages exprimés", "12,5 % des électeurs inscrits", "50 % des votants"], 1,
                "12,5 % des inscrits, et non des votants : c'est plus exigeant quand l'abstention est forte."),
            new("Qui nomme le Premier ministre ?", ["L'Assemblée nationale", "Le président de la République", "Le Sénat"], 1,
                "Le président le nomme (art. 8), mais l'Assemblée peut renverser le Gouvernement par une motion de censure."),
        ],
        [
            new("1986", "Première cohabitation : François Mitterrand nomme Jacques Chirac Premier ministre."),
            new("1993", "Deuxième cohabitation, avec Édouard Balladur."),
            new("1997", "Troisième cohabitation, après une dissolution : Lionel Jospin devient Premier ministre de Jacques Chirac."),
            new("2022", "Pour la première fois depuis 1988, aucun bloc n'obtient la majorité absolue."),
        ],
        "Les cohabitations");

    public static readonly GuideJourney Dissolution = new(
        "dissolution", "La dissolution",
        "Le président peut renvoyer les députés devant les électeurs. Une arme puissante… et risquée.",
        PlitoPose.Surpris, "#6a5acd", Icons.Material.Filled.PowerSettingsNew,
        [
            new("Décision", Icons.Material.Filled.Lightbulb),
            new("Consultations", Icons.Material.Filled.Forum),
            new("Décret", Icons.Material.Filled.Edit),
            new("Élections", Icons.Material.Filled.HowToVote),
            new("Nouvelle Assemblée", Icons.Material.Filled.Groups),
            new("Garde-fous", Icons.Material.Filled.PanTool),
        ],
        [
            new("Une décision du président seul",
                "La dissolution est un pouvoir propre du président de la République : il la décide seul, sans le contreseing du Premier ministre. Il peut l'utiliser pour sortir d'une crise, chercher une majorité ou trancher un désaccord avec l'Assemblée.",
                0, PlitoPose.Reflechit, "C'est un peu le bouton « remise à zéro » de l'Assemblée. À manier avec précaution !", "Art. 12 et 19"),
            new("Les consultations",
                "Avant de dissoudre, le président consulte le Premier ministre et les présidents des deux assemblées. Leur avis n'est pas obligatoire à suivre.",
                1, PlitoPose.BrasCroises, "Il doit demander leur avis… mais il n'est pas obligé de les écouter.", "Art. 12"),
            new("Le décret de dissolution",
                "Le décret met fin au mandat de tous les députés. Le Sénat, lui, n'est pas concerné : il ne peut jamais être dissous.",
                2, PlitoPose.Surpris, "Pouf ! 577 sièges libérés d'un coup.", "Art. 12", GuideVisualKind.HemicycleVide),
            new("Des élections express",
                "Les élections législatives ont lieu vingt jours au moins et quarante jours au plus après la dissolution. La campagne est donc très courte.",
                3, PlitoPose.Court, "Trois à six semaines pour faire campagne : il faut courir vite !", "Art. 12", GuideVisualKind.Delai),
            new("La nouvelle Assemblée",
                "L'Assemblée nouvellement élue se réunit de plein droit le deuxième jeudi qui suit son élection. Le résultat peut renforcer le président… ou lui donner une majorité opposée.",
                4, PlitoPose.PoingsHanches, "Et voilà une Assemblée toute neuve, pas forcément celle que le président espérait.", "Art. 12", GuideVisualKind.HemicyclePlein),
            new("Les garde-fous",
                "Pas de nouvelle dissolution dans l'année qui suit ces élections. La dissolution est aussi impossible pendant un intérim de la présidence et pendant l'exercice des pouvoirs exceptionnels de l'article 16.",
                5, PlitoPose.GardeAVous, "Pas question de dissoudre en boucle : un an de pause obligatoire.", "Art. 7, 12 et 16"),
        ],
        [
            new("Qui peut dissoudre l'Assemblée nationale ?", ["Le Premier ministre", "Le président de la République", "Le Conseil constitutionnel"], 1,
                "C'est un pouvoir propre du président, qui n'a pas besoin du contreseing du Premier ministre."),
            new("Dans quel délai ont lieu les nouvelles élections ?", ["Une semaine", "Entre 20 et 40 jours", "Six mois"], 1,
                "Vingt jours au moins, quarante jours au plus après la dissolution (art. 12)."),
            new("Le Sénat peut-il être dissous ?", YesNo, 1,
                "Non : seule l'Assemblée nationale peut être dissoute. Le Sénat assure la continuité du Parlement."),
            new("Combien de dissolutions la Ve République a-t-elle connues ?", ["2", "6", "12"], 1,
                "Six : 1962, 1968, 1981, 1988, 1997 et 2024."),
        ],
        [
            new("1962", "Charles de Gaulle dissout après le vote d'une motion de censure contre le gouvernement Pompidou ; ses partisans l'emportent."),
            new("1968", "Après les événements de Mai, de Gaulle dissout ; les gaullistes obtiennent une large majorité."),
            new("1981", "François Mitterrand, tout juste élu, dissout pour obtenir une majorité de gauche."),
            new("1988", "Réélu, Mitterrand dissout de nouveau ; la gauche obtient une majorité relative."),
            new("1997", "Jacques Chirac dissout par anticipation et perd : début de la cohabitation avec Lionel Jospin."),
            new("2024", "Emmanuel Macron dissout au soir des élections européennes ; aucun bloc n'obtient la majorité absolue."),
        ],
        "Les six dissolutions de la Ve République");

    public static readonly GuideJourney Senatorial = new(
        "senatoriales", "L'élection des sénateurs",
        "Pas de bureau de vote pour tout le monde : ce sont les grands électeurs qui élisent le Sénat, par moitié tous les trois ans.",
        PlitoPose.GardeAVous, "#3aa04a", Icons.Material.Filled.HowToVote,
        [
            new("Par moitié", Icons.Material.Filled.Event),
            new("Grands électeurs", Icons.Material.Filled.Groups),
            new("Scrutin", Icons.Material.Filled.HowToVote),
            new("Sénateurs", Icons.Material.Filled.Person),
            new("Présidence", Icons.Material.Filled.AccountBalance),
        ],
        [
            new("Un renouvellement par moitié",
                "Les 348 sénateurs sont élus pour six ans, mais le Sénat est renouvelé par moitié tous les trois ans, en septembre. Chaque département appartient à l'une des deux séries. Dernier renouvellement : septembre 2026 ; prochain : 2029.",
                0, PlitoPose.Debout, "Jamais tout le monde en même temps : le Sénat change en douceur.", "Art. 24", GuideVisualKind.SenatMoitie),
            new("Les grands électeurs",
                "Les sénateurs sont élus au suffrage universel indirect, dans chaque département, par un collège d'environ 160 000 grands électeurs : à 95 % des délégués des conseils municipaux, ainsi que les députés, les sénateurs, les conseillers régionaux et départementaux. Pour eux, voter est obligatoire, sous peine d'amende.",
                1, PlitoPose.Salut, "Vous votez pour vos conseillers municipaux… qui élisent ensuite les sénateurs. C'est ça, le suffrage indirect !",
                "Art. 24", GuideVisualKind.Urne),
            new("Deux modes de scrutin",
                "Dans les départements qui élisent un ou deux sénateurs, le scrutin est majoritaire à deux tours, le même jour. Dans ceux qui en élisent trois ou plus, c'est la proportionnelle de liste, avec des listes alternant femmes et hommes.",
                2, PlitoPose.Reflechit, "Petit département : on vote pour une personne. Grand département : on vote pour une liste."),
            new("Qui peut être sénateur ?",
                "Il faut avoir au moins 24 ans. Le mandat dure six ans. Le Sénat représente les collectivités territoriales et les Français établis hors de France.",
                3, PlitoPose.Pouce, "24 ans minimum, contre 18 pour être député ou président.", "Art. 24"),
            new("La présidence du Sénat",
                "Après chaque renouvellement, les sénateurs élisent leur président pour trois ans. Il est le deuxième personnage de l'État : en cas de vacance de la présidence de la République, c'est lui qui assure l'intérim, comme Alain Poher en 1969 et en 1974.",
                4, PlitoPose.GardeAVous, "Le président du Sénat, c'est le remplaçant du président de la République !", "Art. 7 et 32"),
        ],
        [
            new("Qui élit les sénateurs ?", ["Tous les électeurs", "Des grands électeurs, surtout des délégués municipaux", "Les députés"], 1,
                "C'est un suffrage indirect : environ 160 000 grands électeurs, à 95 % issus des conseils municipaux."),
            new("Tous les combien le Sénat est-il renouvelé ?", ["Tous les 3 ans, par moitié", "Tous les 5 ans, en totalité", "Tous les 9 ans"], 0,
                "Mandat de six ans, renouvellement par moitié tous les trois ans."),
            new("Quel âge faut-il avoir au minimum pour être sénateur ?", ["18 ans", "24 ans", "35 ans"], 1,
                "24 ans depuis 2011 (contre 30 ans auparavant)."),
        ]);

    public static readonly GuideJourney Censure = new(
        "censure", "Gouvernement, confiance et censure",
        "Question de confiance, motion de censure, 49.3 : comment l'Assemblée peut renverser le Gouvernement.",
        PlitoPose.BrasCroises, "#eb6834", Icons.Material.Filled.AccountBalance,
        [
            new("Nomination", Icons.Material.Filled.Person),
            new("Confiance", Icons.Material.Filled.Handshake),
            new("Censure", Icons.Material.Filled.PanTool),
            new("49.3", Icons.Material.Filled.Gavel),
            new("Démission", Icons.Material.Filled.PowerSettingsNew),
        ],
        [
            new("Le président nomme le Premier ministre",
                "Le président de la République nomme le Premier ministre puis, sur sa proposition, les ministres. Le Gouvernement détermine et conduit la politique de la Nation ; il est responsable devant l'Assemblée nationale.",
                0, PlitoPose.Salut, "Nommé par le président, mais à la merci des députés : voilà tout l'équilibre de la Ve !", "Art. 8, 20 et 49"),
            new("La question de confiance",
                "Le Premier ministre peut engager la responsabilité du Gouvernement sur son programme ou une déclaration de politique générale. Si une majorité de votants s'y oppose, le Gouvernement doit démissionner.",
                1, PlitoPose.Pouce, "« Me faites-vous confiance ? » Une question qui peut coûter cher.", "Art. 49, al. 1"),
            new("La motion de censure",
                "Un dixième des députés au moins peut déposer une motion de censure. Le vote a lieu 48 heures après le dépôt ; seuls les votes favorables sont comptés, et il faut la majorité absolue des membres de l'Assemblée (289 si aucun siège n'est vacant).",
                2, PlitoPose.PoingsHanches, "Pour renverser le Gouvernement, il ne suffit pas d'être plus nombreux que ses soutiens : il faut 289 voix pour la censure.",
                "Art. 49, al. 2", GuideVisualKind.Majorite, "Majorité absolue des députés"),
            new("Le 49.3",
                "Le Premier ministre peut engager la responsabilité du Gouvernement sur un texte : il est alors adopté sans vote, sauf si une motion de censure, déposée dans les 24 heures, est adoptée. Hors budget et sécurité sociale, ce n'est possible que sur un texte par session.",
                3, PlitoPose.Surpris, "Adopté sans vote ? Oui, sauf si les députés renversent le Gouvernement à la place !", "Art. 49, al. 3"),
            new("La démission du Gouvernement",
                "Si une motion de censure est adoptée ou si la confiance est refusée, le Premier ministre remet la démission du Gouvernement au président de la République. Les ministres expédient alors les affaires courantes jusqu'à la nomination d'un nouveau gouvernement.",
                4, PlitoPose.Gene, "Ça n'est arrivé que deux fois par la censure : en 1962 et en 2024.", "Art. 50"),
        ],
        [
            new("Combien de députés doivent signer une motion de censure ?", ["Un dixième", "La moitié", "Un seul"], 0,
                "Un dixième des membres de l'Assemblée, soit 58 députés."),
            new("Que se passe-t-il quand le Gouvernement utilise le 49.3 ?",
                ["Le texte est adopté sans vote, sauf motion de censure", "L'Assemblée est dissoute", "Le Sénat tranche"], 0,
                "Le texte est considéré comme adopté si aucune motion de censure n'est votée dans les délais."),
            new("Combien de motions de censure ont renversé un gouvernement sous la Ve République ?", ["Aucune", "Deux", "Une dizaine"], 1,
                "Deux : contre le gouvernement Pompidou en octobre 1962 et contre le gouvernement Barnier en décembre 2024."),
        ],
        [
            new("1962", "Le 5 octobre, une motion de censure renverse le gouvernement de Georges Pompidou ; de Gaulle répond par la dissolution."),
            new("2024", "Le 4 décembre, une motion de censure renverse le gouvernement de Michel Barnier, après un 49.3 sur le budget de la sécurité sociale."),
        ],
        "Les gouvernements renversés");

    public static readonly GuideJourney Article493 = new(
        "49-3", "Le 49.3, pas à pas",
        "Faire adopter un texte sans vote : le mécanisme, ses délais, et le pari risqué qu'il représente pour le Gouvernement.",
        PlitoPose.Surpris, "#d64545", Icons.Material.Filled.Gavel,
        [
            new("Texte bloqué", Icons.Material.Filled.Block),
            new("Conseil des ministres", Icons.Material.Filled.Groups),
            new("Engagement", Icons.Material.Filled.RecordVoiceOver),
            new("24 heures", Icons.Material.Filled.Timer),
            new("Vote de la censure", Icons.Material.Filled.HowToVote),
            new("Issue", Icons.Material.Filled.Flag),
        ],
        [
            new("Un texte qui ne passe pas",
                "Le Gouvernement veut faire adopter un texte, mais il n'est pas sûr d'avoir la majorité à l'Assemblée nationale, ou le débat s'enlise sous des milliers d'amendements. L'article 49, alinéa 3, lui offre une porte de sortie.",
                0, PlitoPose.Reflechit, "Pas de majorité, ou un débat sans fin ? Le Gouvernement a une arme dans sa poche…", "Art. 49, al. 3"),
            new("Le feu vert du Conseil des ministres",
                "Le Premier ministre ne peut pas décider seul : le recours au 49.3 doit d'abord faire l'objet d'une délibération du Conseil des ministres, présidé par le président de la République.",
                1, PlitoPose.GardeAVous, "Avant de dégainer, le Premier ministre passe par le Conseil des ministres. C'est la règle.", "Art. 49, al. 3"),
            new("L'engagement de responsabilité",
                "Le Premier ministre monte à la tribune de l'Assemblée et engage la responsabilité du Gouvernement sur le texte. Le débat s'arrête aussitôt : il n'y aura pas de vote sur le texte lui-même.",
                2, PlitoPose.PoingsHanches, "« J'engage la responsabilité de mon Gouvernement. » Une phrase, et le débat s'arrête net !"),
            new("24 heures pour riposter",
                "Les opposants ont 24 heures pour déposer une motion de censure, signée par au moins un dixième des députés (58). Ces motions ne comptent pas dans le plafond de motions que chaque député peut signer par session.",
                3, PlitoPose.Court, "Tic-tac ! L'opposition a une journée pour réunir 58 signatures.", "Art. 49, al. 3",
                GuideVisualKind.Chrono, "24 h"),
            new("Le vote de la motion",
                "La motion est votée au plus tôt 48 heures après son dépôt. Seuls les votes pour la censure sont comptés : il en faut 289, la majorité absolue des membres de l'Assemblée. S'abstenir revient donc à laisser passer le texte.",
                4, PlitoPose.BrasCroises, "Ici, l'abstention profite au Gouvernement : seules les voix pour la censure comptent.", "Art. 49, al. 2",
                GuideVisualKind.Majorite, "289 voix pour renverser le Gouvernement"),
            new("Deux issues possibles",
                "Si la motion est rejetée, le texte est considéré comme adopté par l'Assemblée et poursuit son chemin, au Sénat par exemple. Si elle est adoptée, le texte est rejeté et le Gouvernement doit démissionner.",
                5, PlitoPose.Surpris, "Texte adopté ou Gouvernement renversé : c'est quitte ou double !", "Art. 50", GuideVisualKind.Balance),
            new("Un usage limité depuis 2008",
                "La révision constitutionnelle de 2008 a encadré le 49.3 : il reste possible sans limite pour les budgets de l'État et de la sécurité sociale, mais pour un seul autre texte par session parlementaire.",
                5, PlitoPose.Pouce, "Avant 2008, aucune limite ! Aujourd'hui : les budgets, plus un texte par session."),
        ],
        [
            new("Qui doit délibérer avant le recours au 49.3 ?", ["Le Conseil des ministres", "Le Conseil constitutionnel", "Le Sénat"], 0,
                "Le Premier ministre engage la responsabilité du Gouvernement après délibération du Conseil des ministres."),
            new("De combien de temps disposent les députés pour déposer une motion de censure ?", ["24 heures", "48 heures", "Une semaine"], 0,
                "24 heures après l'engagement de responsabilité. Le vote, lui, a lieu au plus tôt 48 heures après le dépôt."),
            new("Si la motion de censure est rejetée, que devient le texte ?",
                ["Il est considéré comme adopté", "Il est retiré", "Il est soumis à référendum"], 0,
                "Le texte est considéré comme adopté par l'Assemblée, sans vote sur le texte lui-même."),
            new("Hors budgets, sur combien de textes le 49.3 peut-il être utilisé par session ?", ["Aucun", "Un seul", "Trois"], 1,
                "Depuis 2008 : un seul autre texte par session, en plus des lois de finances et de financement de la sécurité sociale."),
        ],
        [
            new("1958", "L'article 49, alinéa 3, est inscrit dans la Constitution de la Ve République pour garantir la stabilité des gouvernements."),
            new("1988-1991", "Michel Rocard, sans majorité absolue, y recourt 28 fois : un record."),
            new("2008", "La révision constitutionnelle limite le 49.3 aux budgets et à un autre texte par session."),
            new("2023", "Élisabeth Borne l'utilise pour la réforme des retraites ; la motion de censure échoue à 9 voix près."),
            new("2024", "Michel Barnier engage sa responsabilité sur le budget de la sécurité sociale : la censure est adoptée, son gouvernement tombe."),
        ],
        "Le 49.3 dans l'histoire");

    public static readonly GuideJourney Ordinances = new(
        "ordonnances", "Les ordonnances",
        "Quand le Parlement autorise le Gouvernement à écrire lui-même ce qui relève normalement de la loi.",
        PlitoPose.Pouce, "#2e8b7a", Icons.Material.Filled.HistoryEdu,
        [
            new("Demande", Icons.Material.Filled.QuestionAnswer),
            new("Habilitation", Icons.Material.Filled.Key),
            new("Conseil d'État", Icons.Material.Filled.Balance),
            new("Signature", Icons.Material.Filled.Draw),
            new("Publication", Icons.Material.Filled.Newspaper),
            new("Ratification", Icons.Material.Filled.Verified),
        ],
        [
            new("Pourquoi des ordonnances ?",
                "Pour exécuter son programme, le Gouvernement peut demander au Parlement l'autorisation de prendre lui-même, pendant un délai limité, des mesures qui relèvent normalement de la loi. C'est plus rapide qu'un long débat, notamment pour des réformes techniques ou urgentes.",
                0, PlitoPose.Reflechit, "Le Gouvernement qui écrit la loi à la place du Parlement ? Oui, mais seulement avec sa permission !", "Art. 38"),
            new("La loi d'habilitation",
                "Le Parlement vote une loi d'habilitation qui fixe le domaine et la finalité des futures ordonnances, ainsi que le délai pendant lequel le Gouvernement pourra les prendre. Comme toute loi, elle peut être soumise au Conseil constitutionnel.",
                1, PlitoPose.Salut, "C'est un chèque, mais pas en blanc : le Parlement fixe le sujet et la date limite.", "Art. 38",
                GuideVisualKind.Majorite, "La loi d'habilitation est votée par le Parlement"),
            new("L'avis du Conseil d'État",
                "Le Gouvernement rédige les ordonnances, puis les soumet pour avis au Conseil d'État, qui vérifie leur solidité juridique. Elles sont ensuite adoptées en Conseil des ministres.",
                2, PlitoPose.BrasCroises, "Le Conseil d'État relit tout à la loupe avant le Conseil des ministres.", "Art. 38"),
            new("La signature du président",
                "Les ordonnances sont signées par le président de la République. En 1986, en pleine cohabitation, François Mitterrand a refusé de signer celles du gouvernement Chirac sur les privatisations : le Gouvernement a dû passer par une loi ordinaire.",
                3, PlitoPose.Gene, "Le président peut-il refuser de signer ? Mitterrand l'a fait en 1986, et le débat dure encore !", "Art. 13",
                GuideVisualKind.Tampon, "Signée"),
            new("Publication et entrée en vigueur",
                "L'ordonnance s'applique dès sa publication au Journal officiel. Tant qu'elle n'est pas ratifiée, elle peut être contestée devant le Conseil d'État.",
                4, PlitoPose.Court, "Publiée au Journal officiel, elle s'applique tout de suite, sans attendre le Parlement."),
            new("La ratification",
                "Le Gouvernement doit déposer un projet de loi de ratification avant la date fixée par la loi d'habilitation, sinon l'ordonnance devient caduque. La ratification, qui doit être expresse depuis 2008, donne à l'ordonnance la valeur d'une loi.",
                5, PlitoPose.Saute, "Ratifiée par le Parlement, l'ordonnance devient une loi à part entière. Mission accomplie !", "Art. 38"),
        ],
        [
            new("Qui autorise le Gouvernement à prendre des ordonnances ?",
                ["Le Parlement, par une loi d'habilitation", "Le Conseil constitutionnel", "Le président seul"], 0,
                "C'est le Parlement qui habilite le Gouvernement, pour un domaine et un délai précis."),
            new("Quel organe donne son avis sur les ordonnances avant le Conseil des ministres ?", ["Le Sénat", "Le Conseil d'État", "La Cour des comptes"], 1,
                "Le Conseil d'État, conseiller juridique du Gouvernement."),
            new("Quand une ordonnance entre-t-elle en vigueur ?", ["Dès sa publication", "Après sa ratification", "Un an après"], 0,
                "Elle s'applique dès sa publication au Journal officiel, avant même d'être ratifiée."),
            new("Que se passe-t-il si le projet de loi de ratification n'est pas déposé à temps ?",
                ["L'ordonnance devient caduque", "Elle est ratifiée d'office", "Rien"], 0,
                "Faute de dépôt avant la date fixée par l'habilitation, l'ordonnance devient caduque."),
        ],
        [
            new("1986", "François Mitterrand refuse de signer les ordonnances de privatisation du gouvernement Chirac."),
            new("2017", "La réforme du code du travail est menée par ordonnances, quelques mois après l'élection d'Emmanuel Macron."),
            new("2020", "Face à la crise sanitaire, le Gouvernement adopte des dizaines d'ordonnances en quelques semaines."),
        ],
        "Des ordonnances qui ont marqué");

    public static readonly GuideJourney Referendum = new(
        "referendum", "Le référendum",
        "Quand les citoyens votent directement une loi ou une révision de la Constitution.",
        PlitoPose.Rire, "#c9a227", Icons.Material.Filled.HowToVote,
        [
            new("Initiative", Icons.Material.Filled.Lightbulb),
            new("Décision", Icons.Material.Filled.AccountBalance),
            new("Campagne", Icons.Material.Filled.Campaign),
            new("Vote", Icons.Material.Filled.HowToVote),
            new("Résultat", Icons.Material.Filled.Verified),
        ],
        [
            new("D'où vient la question ?",
                "Le référendum de l'article 11 est proposé au président par le Gouvernement ou par les deux assemblées. Il peut porter sur l'organisation des pouvoirs publics, les réformes de politique économique, sociale ou environnementale, ou la ratification d'un traité.",
                0, PlitoPose.Reflechit, "Pas de référendum sur n'importe quoi : la Constitution fixe la liste des sujets possibles.", "Art. 11"),
            new("Le référendum d'initiative partagée",
                "Depuis 2008, un cinquième des parlementaires (185) peut proposer un texte, qui doit ensuite recueillir le soutien d'un dixième des électeurs inscrits, soit près de 5 millions de personnes. Si le Parlement ne l'examine pas dans les six mois, le président le soumet au référendum. Aucun n'a encore abouti.",
                0, PlitoPose.Gene, "Près de 5 millions de signatures : la barre est haute, personne ne l'a encore franchie.", "Art. 11"),
            new("La décision du président",
                "C'est le président de la République qui décide de soumettre le texte aux Français. Pour une révision de la Constitution (article 89), le référendum est la règle, sauf si le président préfère réunir le Parlement en Congrès.",
                1, PlitoPose.GardeAVous, "Le Congrès, c'est les 925 parlementaires réunis à Versailles.", "Art. 11 et 89"),
            new("La campagne et le vote",
                "Les partis habilités font campagne pour le oui ou pour le non. Le jour du vote, chaque électeur répond par oui ou par non à la question posée.",
                3, PlitoPose.Salut, "Une seule question, deux réponses possibles. Le plus simple des scrutins !", null, GuideVisualKind.Urne),
            new("Le résultat",
                "Le Conseil constitutionnel veille à la régularité des opérations et proclame les résultats. Si le oui l'emporte, le président promulgue la loi dans les quinze jours.",
                4, PlitoPose.Rire, "Le peuple a parlé : ce qu'il adopte, le Conseil constitutionnel ne le contrôle pas ensuite.", "Art. 60", GuideVisualKind.Majorite, "Plus de 50 % de oui"),
        ],
        [
            new("Combien d'électeurs doivent soutenir un référendum d'initiative partagée ?", ["Un dixième des inscrits", "500 000", "La moitié"], 0,
                "Un dixième des électeurs inscrits, soit près de 5 millions de personnes, en plus d'un cinquième des parlementaires."),
            new("Quand a eu lieu le dernier référendum national ?", ["1969", "2005", "2022"], 1,
                "Le 29 mai 2005, sur le traité établissant une Constitution pour l'Europe ; le non l'a emporté."),
            new("Le référendum d'initiative partagée a-t-il déjà abouti ?", YesNo, 1,
                "Non. La tentative sur la privatisation des aéroports de Paris (2019-2020) a réuni environ un million de soutiens."),
        ],
        [
            new("1962", "Les Français approuvent l'élection du président au suffrage universel direct."),
            new("1969", "Le non l'emporte sur la réforme du Sénat et la régionalisation ; Charles de Gaulle démissionne."),
            new("1992", "Le traité de Maastricht est approuvé de justesse (51 %)."),
            new("2000", "Le quinquennat est adopté : le mandat présidentiel passe de sept à cinq ans."),
            new("2005", "Le non l'emporte sur le traité constitutionnel européen."),
        ],
        "Quelques référendums marquants");

    // Repères historiques d'après la page de la présidence de la République (Ddhc.SourceUrl).
    public static readonly GuideJourney Declaration = new(
        "ddhc", "La Déclaration des droits de l'homme et du citoyen",
        "1789 : dix-sept articles qui fondent nos libertés, et qui s'appliquent toujours aujourd'hui.",
        PlitoPose.GardeAVous, "#7a5230", Icons.Material.Filled.HistoryEdu,
        [
            new("Été 1789", Icons.Material.Filled.WbSunny),
            new("Rédaction", Icons.Material.Filled.Edit),
            new("Vote", Icons.Material.Filled.HowToVote),
            new("Ratification", Icons.Material.Filled.Verified),
            new("Postérité", Icons.Material.Filled.Public),
            new("Aujourd'hui", Icons.Material.Filled.Balance),
        ],
        [
            new("Été 1789 : tout change",
                "Les états généraux, réunis à Versailles, sont devenus l'Assemblée nationale constituante. Son projet : donner une Constitution à la France, précédée d'une déclaration de principes. L'inspiration vient des Lumières et de la Déclaration d'indépendance américaine de 1776.",
                0, PlitoPose.Reflechit, "Avant d'écrire les règles du jeu, l'Assemblée veut proclamer les droits de chacun."),
            new("Cinq députés à la plume",
                "Les projets de déclaration affluent. L'Assemblée charge cinq députés (Démeunier, La Luzerne, Tronchet, Mirabeau et Redon) de les examiner et de les fondre en un seul texte.",
                1, PlitoPose.BrasCroises, "Des dizaines de brouillons à fusionner… Un vrai travail de rédaction collective !", null,
                GuideVisualKind.Parchemin),
            new("Le vote, article par article",
                "Du 20 au 26 août 1789, l'Assemblée vote le texte article par article : un préambule et dix-sept articles, proclamés « en présence et sous les auspices de l'Être suprême ».",
                2, PlitoPose.Salut, "Sept jours de débats pour dix-sept articles. Chaque mot est pesé !", null,
                GuideVisualKind.Majorite, "Adoptée par l'Assemblée constituante"),
            new("Ce que proclame la Déclaration",
                "Les hommes naissent et demeurent libres et égaux en droits. La souveraineté appartient à la Nation, la loi est l'expression de la volonté générale. Elle garantit la présomption d'innocence, la liberté d'opinion et d'expression, et exige la séparation des pouvoirs.",
                2, PlitoPose.Pouce, "Plus bas sur cette page, retournez les 17 cartes pour lire chaque article !", "Art. 1 à 17",
                GuideVisualKind.Balance),
            new("Le roi signe… sous la pression",
                "Louis XVI ne ratifie la Déclaration que le 5 octobre 1789, sous la pression de l'Assemblée et de la foule venue jusqu'à Versailles.",
                3, PlitoPose.Surpris, "Il aura fallu une marche sur Versailles pour obtenir la signature du roi !", null,
                GuideVisualKind.Tampon, "Ratifiée"),
            new("Un modèle pour le monde",
                "Elle sert de préambule à la première Constitution de la Révolution, en 1791. Au XIXe siècle, elle inspire de nombreux textes en Europe et en Amérique latine. La Déclaration universelle des droits de l'homme (Paris, 1948) et la Convention européenne des droits de l'homme (Rome, 1950) se réclament du même héritage.",
                4, PlitoPose.Rire, "Née à Versailles, elle a fait le tour du monde !"),
            new("Toujours en vigueur",
                "Le préambule de la Constitution de 1958 proclame l'attachement du peuple français à la Déclaration. Depuis 1971, le Conseil constitutionnel lui reconnaît une valeur constitutionnelle : une loi qui la méconnaît peut être censurée.",
                5, PlitoPose.Saute, "Plus de deux siècles plus tard, une loi peut encore être censurée au nom de la Déclaration de 1789 !", "Préambule de 1958",
                GuideVisualKind.Balance),
        ],
        [
            new("Quand la Déclaration a-t-elle été votée ?", ["Le 14 juillet 1789", "Du 20 au 26 août 1789", "En 1792"], 1,
                "L'Assemblée constituante l'a votée article par article, du 20 au 26 août 1789."),
            new("Combien d'articles compte-t-elle ?", ["10", "17", "30"], 1,
                "Un préambule et dix-sept articles."),
            new("Quel article proclame que « les hommes naissent et demeurent libres et égaux en droits » ?", ["L'article premier", "L'article 11", "L'article 17"], 0,
                "C'est l'article premier, le plus célèbre."),
            new("Depuis quand le Conseil constitutionnel lui reconnaît-il une valeur constitutionnelle ?", ["1789", "1971", "2008"], 1,
                "Depuis 1971 : elle fait partie des textes au regard desquels les lois sont contrôlées."),
        ],
        [
            new("1776", "Déclaration d'indépendance des États-Unis, l'une des sources d'inspiration."),
            new("1789", "Vote du 20 au 26 août par l'Assemblée constituante ; ratification par Louis XVI le 5 octobre."),
            new("1791", "La Déclaration sert de préambule à la première Constitution de la Révolution."),
            new("1948", "La Déclaration universelle des droits de l'homme est signée à Paris, le 10 décembre."),
            new("1958", "Le préambule de la Constitution de la Ve République proclame l'attachement à la Déclaration."),
            new("1971", "Le Conseil constitutionnel reconnaît sa valeur constitutionnelle."),
        ],
        "De 1789 à nos jours");

    public static readonly GuideJourney Constitution = new(
        "constitution", "La Constitution de 1958",
        "La règle du jeu de la Ve République : comment elle est née, ce qu'elle contient, et comment elle évolue.",
        PlitoPose.PoingsHanches, "#1f4e9c", Icons.Material.Filled.MenuBook,
        [
            new("1958 : la crise", Icons.Material.Filled.Warning),
            new("Rédaction", Icons.Material.Filled.Edit),
            new("Référendum", Icons.Material.Filled.HowToVote),
            new("Promulgation", Icons.Material.Filled.Verified),
            new("Révisions", Icons.Material.Filled.Build),
            new("Gardien", Icons.Material.Filled.Gavel),
        ],
        [
            new("1958 : la IVe République à bout de souffle",
                "Gouvernements renversés à répétition, guerre d'Algérie : en mai 1958, la crise est profonde. Le général de Gaulle est appelé à la tête du Gouvernement et investi le 1er juin. Une loi constitutionnelle du 3 juin 1958 l'autorise à préparer une nouvelle Constitution, en respectant quelques principes : suffrage universel, séparation des pouvoirs, Gouvernement responsable devant le Parlement, indépendance de la justice.",
                0, PlitoPose.Reflechit, "Sous la IVe République, un gouvernement durait en moyenne quelques mois. Il fallait de la stabilité !"),
            new("Le chantier de l'été",
                "Une équipe réunie autour de Michel Debré, garde des Sceaux, rédige le texte pendant l'été. Il reprend des idées exposées par de Gaulle dans son discours de Bayeux en 1946 : un exécutif fort et un président arbitre. Le projet est soumis à un comité consultatif de parlementaires et au Conseil d'État.",
                1, PlitoPose.BrasCroises, "Michel Debré est souvent appelé le « père » de la Constitution.", null,
                GuideVisualKind.Parchemin, "Constitution"),
            new("Le oui du 28 septembre 1958",
                "Les Français approuvent la nouvelle Constitution par référendum, à une très large majorité : près de 80 % de oui.",
                2, PlitoPose.Salut, "Ce sont les citoyens eux-mêmes qui ont adopté la Constitution.", null, GuideVisualKind.Urne),
            new("La Ve République est née",
                "La Constitution est promulguée le 4 octobre 1958. Elle s'ouvre sur un préambule, suivi de l'article premier (« La France est une République indivisible, laïque, démocratique et sociale ») et d'une série de titres : la souveraineté, le Président, le Gouvernement, le Parlement, le Conseil constitutionnel, la justice, les collectivités, l'Europe, la révision…",
                3, PlitoPose.GardeAVous, "Plus bas, explorez l'édifice de la Constitution, titre par titre !", "Art. 1er",
                GuideVisualKind.Tampon, "Promulguée"),
            new("Un équilibre original",
                "Le Gouvernement est responsable devant l'Assemblée nationale, comme dans un régime parlementaire. Mais le président dispose de pouvoirs propres (dissolution, référendum, pouvoirs exceptionnels) et le Parlement est encadré (domaine de la loi limité, 49.3). On parle de « parlementarisme rationalisé ».",
                3, PlitoPose.Pouce, "Un président fort, un Parlement encadré : c'est la marque de fabrique de la Ve.", "Art. 5, 20 et 34",
                GuideVisualKind.Balance),
            new("Un texte qui évolue",
                "La Constitution a été révisée plus de vingt fois : élection du président au suffrage universel direct (1962), saisine du Conseil constitutionnel par 60 députés ou 60 sénateurs (1974), quinquennat (2000), grande réforme de 2008, liberté de recourir à l'IVG (2024). Une révision est votée par les deux assemblées, puis approuvée par référendum ou par le Congrès à la majorité des trois cinquièmes.",
                4, PlitoPose.Court, "Le Congrès, ce sont les députés et les sénateurs réunis à Versailles.", "Art. 89",
                GuideVisualKind.Majorite, "3/5 des suffrages exprimés au Congrès"),
            new("Son gardien : le Conseil constitutionnel",
                "Le Conseil constitutionnel veille à ce que les lois respectent la Constitution et les textes auxquels renvoie son préambule (Déclaration de 1789, préambule de 1946, Charte de l'environnement). Depuis 2010, grâce à la question prioritaire de constitutionnalité, toute personne peut, lors d'un procès, contester une loi déjà en vigueur.",
                5, PlitoPose.Saute, "La Constitution n'est pas qu'un vieux texte : chacun peut s'en servir pour défendre ses droits !", "Art. 61 et 61-1"),
        ],
        [
            new("Quand la Constitution a-t-elle été approuvée par référendum ?", ["Le 28 septembre 1958", "Le 14 juillet 1958", "Le 8 mai 1945"], 0,
                "Le 28 septembre 1958, avant sa promulgation le 4 octobre."),
            new("Qui a dirigé la rédaction du texte ?", ["Georges Pompidou", "Michel Debré", "Jean Moulin"], 1,
                "Michel Debré, garde des Sceaux du gouvernement du général de Gaulle."),
            new("Quelle majorité faut-il au Congrès pour réviser la Constitution ?", ["La moitié", "Les trois cinquièmes", "L'unanimité"], 1,
                "Les trois cinquièmes des suffrages exprimés (article 89)."),
            new("Que ne peut-on jamais réviser ?", ["La forme républicaine du Gouvernement", "La durée du mandat présidentiel", "Le nombre de députés"], 0,
                "Le dernier alinéa de l'article 89 l'interdit."),
        ],
        [
            new("1946", "À Bayeux, le général de Gaulle expose sa conception des institutions : un exécutif fort."),
            new("1958", "Référendum le 28 septembre, promulgation le 4 octobre : naissance de la Ve République."),
            new("1962", "Le président sera élu au suffrage universel direct (référendum)."),
            new("1974", "60 députés ou 60 sénateurs peuvent saisir le Conseil constitutionnel."),
            new("2000", "Le quinquennat remplace le septennat."),
            new("2008", "Grande révision : question prioritaire de constitutionnalité, Défenseur des droits, deux mandats présidentiels consécutifs au plus."),
            new("2024", "La liberté garantie aux femmes de recourir à l'IVG entre dans la Constitution."),
        ],
        "Les grandes dates");

    /// <summary>Les familles de parcours, dans l'ordre du guide.</summary>
    public static IReadOnlyList<GuideCategory> Categories { get; } =
    [
        new("Les fondements", "Les textes qui posent les règles du jeu.", Icons.Material.Filled.AccountBalance, [Declaration, Constitution]),
        new("Voter", "S'inscrire, voter, et comment chaque élection désigne nos représentants.", Icons.Material.Filled.HowToVote,
            [MoreJourneys.Voting, Presidential, MoreJourneys.Campaign, Legislative, Senatorial, MoreJourneys.Municipal, MoreJourneys.Local, Referendum]),
        new("Faire la loi", "Du projet au Journal officiel, le budget, et les raccourcis du Gouvernement.", Icons.Material.Filled.Description,
            [Law, MoreJourneys.Budget, Article493, Ordinances]),
        new("L'équilibre des pouvoirs", "Qui gouverne, qui peut renverser qui, et les règles en temps de crise.", Icons.Material.Filled.Balance,
            [MoreJourneys.Cohabitation, Censure, Dissolution, MoreJourneys.Crisis]),
        new("La France et l'Europe", "Le Parlement européen et les institutions de l'Union.", Icons.Material.Filled.Public,
            [MoreJourneys.European, MoreJourneys.Union]),
    ];

    // Passerelles actualité → guide : premier mot-clé trouvé dans un titre ou un chapô. L'ordre compte (le plus précis d'abord).
    private static readonly (string[] Keys, string JourneyId)[] Links =
    [
        (["49.3", "49-3", "49,3"], "49-3"),
        (["motion de censure", "censurer le gouvernement", "censure du gouvernement"], "censure"),
        (["dissolution", "dissoudre"], "dissolution"),
        (["projet de loi de finances", "PLFSS", "loi spéciale", "budget 20"], "budget"),
        (["cohabitation", "remaniement", "Premier ministre nommé", "nouveau gouvernement"], "cohabitation"),
        (["comptes de campagne", "CNCCFP", "temps de parole", "Arcom", "financement de la campagne"], "campagne"),
        (["procuration", "listes électorales", "inscription sur les listes"], "voter"),
        (["parrainage"], "presidentielle"),
        (["référendum"], "referendum"),
        (["législatives"], "legislatives"),
        (["sénatoriales"], "senatoriales"),
        (["municipales"], "municipales"),
        (["régionales", "départementales"], "locales"),
        (["européennes", "Parlement européen"], "europeennes"),
        (["Commission européenne", "Bruxelles", "directive européenne"], "union-europeenne"),
        (["article 16", "état d'urgence"], "crise"),
        (["Conseil constitutionnel", "révision constitutionnelle", "Constitution"], "constitution"),
    ];

    /// <summary>Le parcours qui aide à comprendre un article d'actualité, d'après son titre et son chapô (ou <c>null</c>).</summary>
    public static GuideJourney? Explain(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        foreach (var (keys, id) in Links)
            if (keys.Any(k => text.Contains(k, StringComparison.OrdinalIgnoreCase)))
                return Find(id);
        return null;
    }

    /// <summary>Tous les parcours, famille par famille.</summary>
    public static IReadOnlyList<GuideJourney> Journeys { get; } = [.. Categories.SelectMany(c => c.Journeys)];

    public static GuideJourney? Find(string? id) => Journeys.FirstOrDefault(j => j.Id == id);

    /// <summary>Parcours suivant dans l'ordre du guide (le premier après le dernier).</summary>
    public static GuideJourney Next(GuideJourney current) =>
        Journeys[(Journeys.ToList().IndexOf(current) + 1) % Journeys.Count];
}
