namespace Politeia.Web.Services;

/// <summary>Un groupe politique et son effectif (apparentés et rattachés compris).</summary>
/// <param name="Color">Couleur usuelle du groupe dans les schémas d'hémicycle.</param>
public sealed record SeatGroup(string Acronym, string Name, int Seats, string Color, string? Leader = null);

/// <summary>Répartition des sièges d'une institution à une date donnée.</summary>
/// <param name="Total">Nombre de sièges prévus par les textes.</param>
/// <param name="Unaffiliated">Membres siégeant hors de tout groupe (non-inscrits).</param>
/// <param name="Vacant">Sièges vacants à la date indiquée.</param>
/// <remarks><paramref name="Groups"/> est ordonné de la gauche vers la droite de l'hémicycle.</remarks>
public sealed record Composition(
    int Total, IReadOnlyList<SeatGroup> Groups, int Unaffiliated, int Vacant,
    string AsOf, string SourceLabel, string SourceUrl)
{
    public int Seated => Total - Vacant;

    /// <summary>Majorité absolue des membres en exercice : la moitié plus un.</summary>
    public int AbsoluteMajority => Seated / 2 + 1;
}

/// <summary>Un membre du Conseil constitutionnel.</summary>
public sealed record Justice(string Name, string Role, string AppointedBy, int From, int Until);

/// <summary>Une date clé de l'histoire d'une institution.</summary>
public sealed record Milestone(string Year, string Text);

/// <summary>Une disposition constitutionnelle résumée, avec son article.</summary>
public sealed record Provision(string Article, string Text);

public sealed record Institution(
    string Id, string Name, string Seat, string Summary,
    IReadOnlyList<Provision> Constitution,
    IReadOnlyList<string> Functioning,
    IReadOnlyList<Milestone> History,
    Composition? Composition = null,
    IReadOnlyList<Justice>? Members = null);

/// <summary>Une étape du parcours d'une loi.</summary>
public sealed record LawStep(string Title, string Text, string? Article = null);

/// <summary>Un procédé particulier qui s'écarte du parcours ordinaire.</summary>
public sealed record LawVariant(string Title, string Text);

/// <summary>Une entrée du lexique.</summary>
public sealed record GlossaryTerm(string Term, string Definition, string? Reference = null);

/// <summary>
/// Le mémo des institutions : rôle, fonctionnement, composition et histoire de l'Assemblée nationale,
/// du Sénat et du Conseil constitutionnel, parcours d'une loi et lexique.
/// Les compositions sont des photographies datées : à mettre à jour après chaque changement notable.
/// </summary>
public static class InstitutionMemo
{
    public const string ConstitutionUrl = "https://www.legifrance.gouv.fr/loda/id/LEGITEXT000006071194";

    public static readonly Institution Assembly = new(
        "assemblee", "Assemblée nationale", "Palais Bourbon, Paris",
        "Chambre basse du Parlement, élue au suffrage universel direct. Elle vote la loi avec le Sénat, a le dernier mot en cas de désaccord et peut renverser le Gouvernement.",
        [
            new("Art. 24", "Le Parlement vote la loi, contrôle l'action du Gouvernement et évalue les politiques publiques. Les députés, 577 au plus, sont élus au suffrage direct."),
            new("Art. 12", "Le président de la République peut dissoudre l'Assemblée après consultation du Premier ministre et des présidents des assemblées. Pas de nouvelle dissolution dans l'année qui suit les élections."),
            new("Art. 45", "En cas de désaccord persistant avec le Sénat, le Gouvernement peut demander à l'Assemblée de statuer définitivement."),
            new("Art. 49", "Le Gouvernement est responsable devant l'Assemblée : question de confiance, motion de censure, engagement de responsabilité sur un texte (« 49.3 »)."),
            new("Art. 47 et 47-1", "Les projets de loi de finances et de financement de la sécurité sociale sont d'abord soumis à l'Assemblée."),
        ],
        [
            "577 députés élus pour 5 ans au scrutin uninominal majoritaire à deux tours, dans 577 circonscriptions (539 dans l'Hexagone, 27 en outre-mer, 11 pour les Français de l'étranger).",
            "Pour se maintenir au second tour, un candidat doit réunir au moins 12,5 % des électeurs inscrits (ou figurer parmi les deux premiers).",
            "Le président de l'Assemblée est élu pour toute la législature ; le reste du Bureau (vice-présidents, questeurs, secrétaires) est renouvelé chaque année.",
            "Un groupe politique doit compter au moins 15 députés. Les députés peuvent s'y apparenter ; ceux qui ne rejoignent aucun groupe sont « non inscrits ».",
            "Le travail législatif commence en commission (8 commissions permanentes au plus, art. 43), puis se poursuit en séance publique.",
            "La session ordinaire court d'octobre à fin juin ; des sessions extraordinaires peuvent être convoquées en juillet ou en septembre.",
            "Une motion de censure doit être signée par un dixième des députés et adoptée à la majorité absolue des membres : elle entraîne la démission du Gouvernement.",
        ],
        [
            new("1789", "Le 17 juin, les députés du tiers état se proclament « Assemblée nationale » ; serment du Jeu de paume le 20 juin."),
            new("1798", "Le Conseil des Cinq-Cents s'installe au Palais Bourbon, siège de la chambre basse depuis lors."),
            new("1848", "Suffrage universel masculin : l'Assemblée constituante de la IIe République est élue par tous les hommes majeurs."),
            new("1875", "IIIe République : la Chambre des députés forme le Parlement avec le Sénat."),
            new("1945", "Premières élections législatives auxquelles les femmes votent et sont élues (33 députées)."),
            new("1946", "IVe République : la chambre basse reprend le nom d'Assemblée nationale et domine le régime."),
            new("1958", "Ve République : parlementarisme « rationalisé », le Gouvernement maîtrise une partie de l'ordre du jour."),
            new("2008", "Révision constitutionnelle : ordre du jour partagé, texte de la commission discuté en séance, droits de l'opposition."),
            new("2024", "Dissolution du 9 juin ; la XVIIe législature, élue en juillet, n'offre de majorité absolue à aucun bloc."),
        ],
        Composition: new(
            577,
            [
                new("GDR", "Gauche démocrate et républicaine", 17, "#a3001b"),
                new("LFI-NFP", "La France insoumise – Nouveau Front populaire", 70, "#d9304a"),
                new("EcoS", "Écologiste et social", 38, "#3aa04a"),
                new("SOC", "Socialistes et apparentés", 67, "#ec6fa0"),
                new("LIOT", "Libertés, indépendants, outre-mer et territoires", 23, "#c9a227"),
                new("DEM", "Les Démocrates", 37, "#f28c28"),
                new("EPR", "Ensemble pour la République", 90, "#f7c948"),
                new("HOR", "Horizons & Indépendants", 34, "#2bb3d6"),
                new("DR", "Droite républicaine", 47, "#2a6fd6"),
                new("UDR", "Union des droites pour la République", 17, "#6a5acd"),
                new("RN", "Rassemblement national", 118, "#334a9c"),
            ],
            Unaffiliated: 11, Vacant: 8,
            AsOf: "6 octobre 2026 (8 sièges vacants après l'élection de députés au Sénat)",
            SourceLabel: "Assemblée nationale, composition des groupes",
            SourceUrl: "https://www2.assemblee-nationale.fr/17/les-groupes-politiques/modifications-a-la-composition-des-groupes"));

    public static readonly Institution Senate = new(
        "senat", "Sénat", "Palais du Luxembourg, Paris",
        "Chambre haute du Parlement, élue au suffrage indirect. Elle représente les collectivités territoriales, vote la loi avec l'Assemblée mais ne peut ni renverser le Gouvernement ni être dissoute.",
        [
            new("Art. 24", "Le Sénat, 348 membres au plus, est élu au suffrage indirect. Il assure la représentation des collectivités territoriales ; les Français établis hors de France y sont représentés."),
            new("Art. 7", "En cas de vacance ou d'empêchement du président de la République, le président du Sénat exerce provisoirement ses fonctions."),
            new("Art. 39", "Les projets de loi ayant pour principal objet l'organisation des collectivités territoriales sont d'abord soumis au Sénat."),
            new("Art. 46", "Les lois organiques relatives au Sénat doivent être votées dans les mêmes termes par les deux assemblées."),
            new("Art. 89", "Une révision de la Constitution exige l'accord du Sénat : le texte doit être voté en termes identiques par les deux chambres."),
        ],
        [
            "348 sénateurs élus pour 6 ans ; le Sénat est renouvelé par moitié tous les 3 ans (dernier renouvellement : 27 septembre 2026).",
            "Ils sont élus dans chaque département par un collège d'environ 160 000 grands électeurs, composé à 95 % de délégués des conseils municipaux, ainsi que des députés, sénateurs, conseillers régionaux et départementaux.",
            "Scrutin majoritaire à deux tours dans les départements élisant 1 ou 2 sénateurs, scrutin proportionnel de liste dans ceux qui en élisent 3 ou plus.",
            "Le président du Sénat est élu après chaque renouvellement, pour 3 ans. Il nomme trois membres du Conseil constitutionnel.",
            "Un groupe politique doit compter au moins 10 sénateurs. Le travail législatif s'organise autour de 7 commissions permanentes.",
            "Le Sénat ne peut pas censurer le Gouvernement, mais celui-ci peut lui demander d'approuver une déclaration de politique générale (art. 49, al. 4).",
        ],
        [
            new("1795", "Directoire : création du Conseil des Anciens, première chambre haute."),
            new("1799", "Consulat : Sénat conservateur, chargé de veiller à la Constitution."),
            new("1814", "Restauration : Chambre des pairs, nommés par le roi, souvent héréditaires."),
            new("1875", "IIIe République : le Sénat, élu au suffrage indirect, devient le « grand conseil des communes de France »."),
            new("1946", "IVe République : la chambre haute devient le Conseil de la République, au rôle surtout consultatif."),
            new("1958", "Ve République : le Sénat retrouve son nom et un véritable pouvoir législatif."),
            new("1969", "Échec du référendum sur la réforme du Sénat et la régionalisation ; le général de Gaulle démissionne. Alain Poher, président du Sénat, assure l'intérim (comme en 1974)."),
            new("2003", "Réforme : mandat ramené de 9 à 6 ans, renouvellement par moitié (appliqué à partir de 2011)."),
            new("2011", "Pour la première fois, la gauche obtient la majorité ; Jean-Pierre Bel préside le Sénat jusqu'en 2014."),
            new("2026", "La droite et le centre conservent la majorité ; un groupe lié au RN est créé pour la première fois. Gérard Larcher est réélu président."),
        ],
        Composition: new(
            348,
            [
                new("CRCE-K", "Communiste républicain citoyen et écologiste – Kanaky", 18, "#a3001b", "Cécile Cukierman"),
                new("GEST", "Écologiste – Solidarité et territoires", 15, "#3aa04a", "Mélanie Vogel"),
                new("SER", "Socialiste, écologiste et républicain", 62, "#ec6fa0", "Patrick Kanner"),
                new("RDSE", "Rassemblement démocratique et social européen", 18, "#c9a227", "Maryse Carrère"),
                new("RDPI", "Rassemblement des démocrates, progressistes et indépendants", 16, "#f7c948", "Xavier Iacovelli"),
                new("UC", "Union centriste", 63, "#f28c28", "Hervé Marseille"),
                new("LIRT", "Les Indépendants – République et territoires", 14, "#2bb3d6", "Claude Malhuret"),
                new("LR", "Les Républicains", 124, "#2a6fd6", "Mathieu Darnaud"),
                new("UNT", "Union nationale pour les territoires (RN et alliés)", 15, "#334a9c", "Edwige Diaz"),
            ],
            Unaffiliated: 3, Vacant: 0,
            AsOf: "1er novembre 2026",
            SourceLabel: "Sénat, composition des groupes",
            SourceUrl: "https://www.senat.fr/themas/infocompo_encours/infocompo_encours.html"));

    public static readonly Institution Council = new(
        "conseil-constitutionnel", "Conseil constitutionnel", "Palais-Royal, Paris",
        "Juridiction chargée de vérifier que les lois respectent la Constitution et de veiller à la régularité des élections nationales et des référendums. Ses décisions s'imposent à tous et sont sans recours.",
        [
            new("Art. 56", "Neuf membres nommés pour 9 ans, mandat non renouvelable, renouvelés par tiers tous les 3 ans : trois par le président de la République, trois par le président de l'Assemblée, trois par le président du Sénat. Les anciens présidents de la République en sont membres de droit."),
            new("Art. 58 à 60", "Il veille à la régularité de l'élection présidentielle, proclame les résultats, juge le contentieux des législatives et des sénatoriales et contrôle les référendums."),
            new("Art. 61", "Contrôle a priori : les lois organiques et les règlements des assemblées lui sont obligatoirement soumis ; les autres lois peuvent l'être avant leur promulgation."),
            new("Art. 61-1", "Question prioritaire de constitutionnalité (QPC) : tout justiciable peut contester une loi déjà en vigueur qui porterait atteinte aux droits et libertés garantis par la Constitution."),
            new("Art. 62", "Une disposition déclarée inconstitutionnelle ne peut être promulguée ou est abrogée. Ses décisions ne sont susceptibles d'aucun recours."),
        ],
        [
            "Le président du Conseil est nommé par le président de la République ; sa voix est prépondérante en cas de partage.",
            "Depuis 2008, chaque nomination est soumise à l'avis de la commission compétente de chaque assemblée, qui peut s'y opposer à la majorité des trois cinquièmes (art. 13).",
            "Saisine a priori : par le président de la République, le Premier ministre, les présidents des deux assemblées, ou 60 députés ou 60 sénateurs (depuis 1974).",
            "Il statue dans un délai d'un mois, ramené à huit jours en cas d'urgence demandée par le Gouvernement. Pour une QPC transmise par le Conseil d'État ou la Cour de cassation, le délai est de trois mois.",
            "Il juge au regard du « bloc de constitutionnalité » : Constitution de 1958, Déclaration des droits de l'homme et du citoyen de 1789, Préambule de 1946 et Charte de l'environnement de 2004.",
            "Il peut déclarer une loi conforme, non conforme (totalement ou partiellement) ou conforme sous réserve d'interprétation. Il censure aussi les « cavaliers législatifs ».",
        ],
        [
            new("1946", "IVe République : un Comité constitutionnel, aux pouvoirs très limités, préfigure le contrôle de constitutionnalité."),
            new("1958", "La Constitution crée le Conseil constitutionnel, d'abord conçu pour cantonner le Parlement à son domaine."),
            new("1971", "Décision « Liberté d'association » du 16 juillet : il contrôle désormais la loi au regard des droits fondamentaux du Préambule."),
            new("1974", "Réforme voulue par Valéry Giscard d'Estaing : 60 députés ou 60 sénateurs peuvent le saisir, ce qui en fait un outil de l'opposition."),
            new("1986", "Robert Badinter préside le Conseil jusqu'en 1995."),
            new("2008", "Création de la question prioritaire de constitutionnalité, entrée en vigueur le 1er mars 2010."),
            new("2025", "Richard Ferrand succède à Laurent Fabius à la présidence, après un vote serré des commissions parlementaires."),
        ],
        Members:
        [
            new("Richard Ferrand", "Président", "le président de la République", 2025, 2034),
            new("Laurence Vichnievsky", "Membre", "la présidente de l'Assemblée nationale", 2025, 2034),
            new("Philippe Bas", "Membre", "le président du Sénat", 2025, 2034),
            new("Jacqueline Gourault", "Membre", "le président de la République", 2022, 2031),
            new("Véronique Malbec", "Membre", "le président de l'Assemblée nationale", 2022, 2031),
            new("François Séners", "Membre", "le président du Sénat", 2022, 2031),
            new("Jacques Mézard", "Membre", "le président de la République", 2019, 2028),
            new("Alain Juppé", "Membre", "le président de l'Assemblée nationale", 2019, 2028),
            new("François Pillet", "Membre", "le président du Sénat", 2019, 2028),
        ]);

    public const string CouncilSourceUrl = "https://www.conseil-constitutionnel.fr/";

    public static IReadOnlyList<Institution> Institutions { get; } = [Assembly, Senate, Council, .. MoreInstitutions.All];

    public static IReadOnlyList<LawStep> LawSteps { get; } =
    [
        new("1. L'initiative",
            "Un texte naît soit du Gouvernement (projet de loi : avis du Conseil d'État, étude d'impact, délibération en Conseil des ministres), soit d'un parlementaire (proposition de loi). Il est déposé sur le bureau de l'une des deux assemblées.",
            "Art. 39"),
        new("2. L'examen en commission",
            "La commission compétente désigne un rapporteur, auditionne, puis examine et amende le texte. C'est le texte adopté par la commission qui est ensuite discuté en séance.",
            "Art. 42 et 43"),
        new("3. La séance publique",
            "Discussion générale, puis examen article par article : chaque amendement est débattu et voté. Le texte est enfin adopté ou rejeté dans son ensemble, parfois lors d'un vote solennel.",
            "Art. 44"),
        new("4. La navette",
            "Le texte adopté passe à l'autre assemblée, qui peut le modifier. Il fait des allers-retours jusqu'à être voté dans les mêmes termes par les deux chambres (« adoption conforme »). Seuls les articles encore en discussion sont réexaminés.",
            "Art. 45"),
        new("5. La commission mixte paritaire",
            "Après deux lectures par chambre (une seule en procédure accélérée), le Gouvernement peut réunir 7 députés et 7 sénateurs pour trouver un texte commun, soumis ensuite aux deux assemblées.",
            "Art. 45"),
        new("6. Le dernier mot",
            "Si la CMP échoue ou si son texte n'est pas adopté, après une nouvelle lecture dans chaque chambre, le Gouvernement peut demander à l'Assemblée nationale de statuer définitivement.",
            "Art. 45, al. 4"),
        new("7. Le contrôle de constitutionnalité",
            "Avant la promulgation, le Conseil constitutionnel peut être saisi (obligatoirement pour une loi organique). Il valide, censure en tout ou partie, ou émet des réserves d'interprétation.",
            "Art. 61"),
        new("8. La promulgation",
            "Le président de la République promulgue la loi dans les 15 jours suivant sa transmission. Il peut, une seule fois, demander une nouvelle délibération au Parlement.",
            "Art. 10"),
        new("9. La publication et l'application",
            "La loi est publiée au Journal officiel et entre en vigueur, sauf mention contraire, le lendemain. Beaucoup de dispositions attendent toutefois des décrets d'application pris par le Gouvernement.",
            null),
    ];

    public static IReadOnlyList<LawVariant> LawVariants { get; } =
    [
        new("Lois de finances et de financement de la sécurité sociale",
            "D'abord examinées par l'Assemblée, dans des délais contraints : 70 jours pour le budget, 50 jours pour la sécurité sociale. Faute de vote à temps, le Gouvernement peut les mettre en œuvre par ordonnance (art. 47 et 47-1)."),
        new("Lois organiques",
            "Elles précisent l'organisation des pouvoirs publics. Délai de réflexion avant la discussion, majorité absolue des députés en lecture définitive, contrôle obligatoire du Conseil constitutionnel (art. 46)."),
        new("Révision de la Constitution",
            "Le texte doit être voté en termes identiques par les deux assemblées, puis approuvé par référendum ou, s'il s'agit d'un projet, par le Parlement réuni en Congrès à la majorité des trois cinquièmes (art. 89)."),
        new("Référendum législatif",
            "Le président de la République peut soumettre directement au peuple certains projets de loi. Le référendum d'initiative partagée exige un cinquième des parlementaires et un dixième des électeurs (art. 11)."),
        new("Ordonnances",
            "Le Parlement habilite le Gouvernement à légiférer lui-même sur un sujet et pour une durée limités. Les ordonnances doivent ensuite être ratifiées (art. 38)."),
        new("Article 49.3",
            "Le Premier ministre engage la responsabilité du Gouvernement sur un texte : il est adopté sans vote, sauf si une motion de censure, déposée dans les 24 heures, est votée. Hors budget, utilisable sur un seul texte par session."),
    ];

    public static IReadOnlyList<GlossaryTerm> Glossary { get; } =
    [
        new("Amendement", "Proposition de modification d'un texte en discussion, déposée par un parlementaire, une commission ou le Gouvernement. Il doit avoir un lien, même indirect, avec le texte ; il ne peut pas créer ou aggraver une charge publique.", "Art. 40 et 44"),
        new("Sous-amendement", "Modification apportée à un amendement, sans pouvoir en contredire le sens."),
        new("Arrêté", "Décision administrative prise par un ministre, un préfet ou un maire, inférieure au décret dans la hiérarchie des normes."),
        new("Bloc de constitutionnalité", "Ensemble des textes de valeur constitutionnelle : Constitution de 1958, Déclaration de 1789, Préambule de 1946, Charte de l'environnement."),
        new("Cavalier législatif", "Disposition sans rapport avec l'objet du texte, introduite par amendement. Le Conseil constitutionnel la censure."),
        new("Circulaire", "Instruction adressée par un ministre à ses services pour expliquer l'application d'un texte ; elle ne crée en principe pas de règle nouvelle."),
        new("Commission d'enquête", "Commission temporaire chargée de recueillir des informations sur des faits précis ou la gestion d'un service public ; les personnes convoquées doivent déposer sous serment."),
        new("Commission mixte paritaire (CMP)", "Réunion de 7 députés et 7 sénateurs chargée de proposer un texte commun quand les deux chambres ne s'accordent pas.", "Art. 45"),
        new("Congrès", "Réunion des deux assemblées à Versailles, notamment pour adopter une révision constitutionnelle à la majorité des trois cinquièmes.", "Art. 89"),
        new("Constitution", "Texte fondamental qui organise les pouvoirs publics et garantit les droits. Celle de la Ve République date du 4 octobre 1958 ; elle a été révisée 25 fois entre 1958 et 2024."),
        new("Décret", "Acte réglementaire signé par le Premier ministre (ou par le président de la République pour les décrets délibérés en Conseil des ministres). Certains exigent l'avis du Conseil d'État (« décret en Conseil d'État »).", "Art. 13, 21 et 37"),
        new("Décret d'application", "Décret qui précise les modalités de mise en œuvre d'une loi. Sans lui, une partie de la loi reste inapplicable."),
        new("Dissolution", "Décision du président de la République de mettre fin au mandat des députés avant son terme ; des élections ont lieu 20 à 40 jours plus tard.", "Art. 12"),
        new("Domaine de la loi / du règlement", "La Constitution énumère les matières réservées à la loi (art. 34) ; tout le reste relève du pouvoir réglementaire du Gouvernement (art. 37).", "Art. 34 et 37"),
        new("Groupe politique", "Rassemblement de parlementaires partageant des affinités politiques. Les membres « apparentés » ou « rattachés » s'y associent sans adhérer pleinement ; les « non-inscrits » n'appartiennent à aucun groupe."),
        new("Hiérarchie des normes", "Ordre des règles de droit : Constitution, puis traités et droit européen, puis lois, puis règlements (décrets, arrêtés). Une norme doit respecter celles qui lui sont supérieures."),
        new("Journal officiel (JO)", "Publication quotidienne de la République où paraissent lois, décrets et arrêtés ; c'est elle qui les rend opposables à tous."),
        new("Lecture", "Examen complet d'un texte par une assemblée. La « lecture définitive » est celle où l'Assemblée nationale tranche seule."),
        new("Loi ordinaire", "Texte voté par le Parlement dans le domaine de l'article 34."),
        new("Loi organique", "Loi qui précise l'organisation et le fonctionnement des pouvoirs publics, adoptée selon une procédure renforcée.", "Art. 46"),
        new("Loi de finances", "Loi qui fixe chaque année les recettes et les dépenses de l'État (le budget).", "Art. 47"),
        new("Loi de financement de la sécurité sociale", "Loi annuelle qui fixe les objectifs de dépenses et les prévisions de recettes de la sécurité sociale.", "Art. 47-1"),
        new("Majorité absolue / relative", "La majorité absolue est la moitié des voix plus une (289 sièges sur 577 à l'Assemblée) ; une majorité relative désigne seulement le groupe ou la coalition la plus nombreuse."),
        new("Motion de censure", "Texte par lequel les députés mettent en cause la responsabilité du Gouvernement. Signée par un dixième des députés, adoptée à la majorité absolue, elle oblige le Gouvernement à démissionner.", "Art. 49"),
        new("Motion de rejet préalable", "Motion qui, si elle est adoptée, entraîne le rejet d'un texte avant même l'examen de ses articles."),
        new("Navette parlementaire", "Va-et-vient d'un texte entre l'Assemblée nationale et le Sénat jusqu'à son adoption en termes identiques.", "Art. 45"),
        new("Niche parlementaire", "Journée de séance réservée chaque mois à l'ordre du jour fixé par un groupe d'opposition ou minoritaire.", "Art. 48"),
        new("Ordonnance", "Mesure prise par le Gouvernement dans le domaine de la loi, après habilitation du Parlement. Elle doit être ratifiée pour acquérir valeur législative.", "Art. 38"),
        new("Procédure accélérée", "Procédure engagée par le Gouvernement qui permet de convoquer une CMP après une seule lecture dans chaque assemblée.", "Art. 45"),
        new("Projet / proposition de loi", "Un projet de loi est déposé par le Gouvernement ; une proposition de loi par un ou plusieurs parlementaires.", "Art. 39"),
        new("Promulgation", "Acte par lequel le président de la République atteste qu'une loi a été régulièrement adoptée et ordonne son exécution.", "Art. 10"),
        new("Question au Gouvernement", "Question posée en séance à un ministre, chaque semaine, pour contrôler l'action du Gouvernement."),
        new("Question de confiance", "Le Premier ministre engage la responsabilité du Gouvernement sur son programme ou une déclaration de politique générale ; un vote négatif l'oblige à démissionner.", "Art. 49, al. 1"),
        new("Question prioritaire de constitutionnalité (QPC)", "Droit pour toute personne partie à un procès de soutenir qu'une loi porte atteinte à ses droits et libertés constitutionnels. Filtrée par le Conseil d'État ou la Cour de cassation.", "Art. 61-1"),
        new("Référendum", "Vote par lequel les citoyens adoptent ou rejettent directement un texte (loi ou révision constitutionnelle).", "Art. 11 et 89"),
        new("Saisine", "Acte qui permet de soumettre une affaire à une juridiction, par exemple une loi au Conseil constitutionnel."),
        new("Session parlementaire", "Période durant laquelle le Parlement siège : session ordinaire d'octobre à juin, sessions extraordinaires sur convocation.", "Art. 28 et 29"),
        new("Transposition", "Intégration en droit français d'une directive européenne, par une loi ou un règlement, dans le délai fixé par l'Union."),
        new("49.3", "Voir « Article 49.3 » dans le parcours d'une loi : adoption d'un texte sans vote, sauf motion de censure.", "Art. 49, al. 3"),
    ];
}
