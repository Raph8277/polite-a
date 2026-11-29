namespace Politeia.Web.Services;

/// <summary>Fiches institutions complémentaires du mémo (sans composition détaillée).</summary>
public static class MoreInstitutions
{
    public static readonly Institution President = new(
        "president", "Président de la République", "Palais de l'Élysée, Paris",
        "Chef de l'État, élu pour cinq ans au suffrage universel direct. Il nomme le Premier ministre, préside le Conseil des ministres, peut dissoudre l'Assemblée et il est le chef des armées.",
        [
            new("Art. 5", "Il veille au respect de la Constitution, assure le fonctionnement régulier des pouvoirs publics et la continuité de l'État ; il est garant de l'indépendance nationale et de l'intégrité du territoire."),
            new("Art. 6 et 7", "Élu pour cinq ans au suffrage universel direct, à la majorité absolue des suffrages exprimés, au besoin en deux tours ; nul ne peut exercer plus de deux mandats consécutifs."),
            new("Art. 8 et 9", "Il nomme le Premier ministre et, sur sa proposition, les ministres ; il préside le Conseil des ministres."),
            new("Art. 10", "Il promulgue les lois dans les quinze jours et peut demander une nouvelle délibération au Parlement."),
            new("Art. 11, 12 et 16", "Il peut soumettre certains projets au référendum, dissoudre l'Assemblée nationale et, en cas de crise grave, exercer des pouvoirs exceptionnels."),
            new("Art. 15 et 52", "Il est chef des armées, négocie et ratifie les traités."),
            new("Art. 67 et 68", "Il n'est pas responsable des actes accomplis en cette qualité, mais peut être destitué par le Parlement réuni en Haute Cour."),
        ],
        [
            "Le président actuel, Emmanuel Macron, a été élu en 2017 et réélu en 2022 ; son second mandat s'achève en mai 2027.",
            "Certains actes du président doivent être contresignés par le Premier ministre ; d'autres, comme la dissolution, le recours au référendum ou la nomination du Premier ministre, sont des pouvoirs propres.",
            "Il s'adresse au Parlement par des messages lus dans les assemblées, et peut prendre la parole devant le Congrès réuni à Versailles depuis 2008.",
            "En cas de vacance, le président du Sénat assure l'intérim jusqu'à une nouvelle élection, organisée dans un délai de 20 à 35 jours.",
        ],
        [
            new("1848", "Louis-Napoléon Bonaparte, premier président de la République élu au suffrage universel."),
            new("1959", "Charles de Gaulle, premier président de la Ve République, élu par un collège de grands électeurs."),
            new("1962", "Le référendum instaure l'élection du président au suffrage universel direct ; première élection en 1965."),
            new("2000", "Le quinquennat remplace le septennat, à partir de 2002."),
            new("2008", "Pas plus de deux mandats consécutifs ; le président peut s'exprimer devant le Congrès."),
        ]);

    public static readonly Institution Government = new(
        "gouvernement", "Gouvernement", "Hôtel de Matignon, Paris",
        "Le Premier ministre et les ministres. Le Gouvernement détermine et conduit la politique de la Nation et répond de son action devant l'Assemblée nationale.",
        [
            new("Art. 20", "Le Gouvernement détermine et conduit la politique de la Nation ; il dispose de l'administration et de la force armée. Il est responsable devant le Parlement."),
            new("Art. 21", "Le Premier ministre dirige l'action du Gouvernement, assure l'exécution des lois et exerce le pouvoir réglementaire."),
            new("Art. 23", "Les fonctions de ministre sont incompatibles avec un mandat parlementaire."),
            new("Art. 39 et 44", "Le Gouvernement dépose des projets de loi et peut amender les textes en discussion."),
            new("Art. 49 et 50", "Il engage sa responsabilité devant l'Assemblée ; il démissionne si la censure est votée ou la confiance refusée."),
        ],
        [
            "Le Gouvernement comprend des ministres, des ministres délégués et des secrétaires d'État ; sa composition varie d'un gouvernement à l'autre.",
            "Le Premier ministre siège à l'hôtel de Matignon ; il arbitre entre les ministères et coordonne l'action gouvernementale.",
            "Le Conseil des ministres, présidé par le président de la République, se réunit chaque semaine à l'Élysée.",
            "Les ministres répondent aux questions des parlementaires, notamment lors des séances de questions au Gouvernement.",
        ],
        [
            new("1959", "Michel Debré, premier Premier ministre de la Ve République."),
            new("1991", "Édith Cresson, première femme Première ministre."),
            new("2008", "La révision constitutionnelle renforce le contrôle du Parlement sur le Gouvernement."),
            new("2024", "Le gouvernement de Michel Barnier est renversé par une motion de censure, une première depuis 1962."),
        ]);

    public static readonly Institution StateCouncil = new(
        "conseil-d-etat", "Conseil d'État", "Palais-Royal, Paris",
        "Conseiller juridique du Gouvernement et plus haute juridiction administrative : il juge les litiges entre les citoyens et l'administration.",
        [
            new("Art. 37 et 38", "Il est consulté sur certains décrets et sur les ordonnances."),
            new("Art. 39", "Les projets de loi sont soumis à son avis avant leur adoption en Conseil des ministres ; les présidents des assemblées peuvent aussi lui soumettre des propositions de loi."),
            new("Art. 61-1", "Il transmet au Conseil constitutionnel les questions prioritaires de constitutionnalité soulevées devant les juridictions administratives."),
        ],
        [
            "Il juge en dernier ressort les litiges administratifs, au sommet des tribunaux administratifs et des cours administratives d'appel.",
            "Il peut annuler un décret ou une décision d'une autorité administrative contraire au droit.",
            "Son juge des référés peut suspendre en urgence une décision qui porte une atteinte grave à une liberté fondamentale.",
            "Son vice-président en assure la présidence effective.",
        ],
        [
            new("1799", "Création par Napoléon Bonaparte, sous le Consulat."),
            new("1872", "Il rend la justice « au nom du peuple français » : fin de la justice retenue."),
            new("1953", "Création des tribunaux administratifs, qui jugent en premier ressort."),
            new("2000", "Création du référé-liberté, qui permet de saisir le juge en urgence."),
        ]);

    public static readonly Institution CourtOfAudit = new(
        "cour-des-comptes", "Cour des comptes", "Palais Cambon, Paris",
        "Juridiction financière indépendante : elle contrôle le bon emploi de l'argent public et aide le Parlement et le Gouvernement à évaluer les politiques publiques.",
        [
            new("Art. 47-2", "Elle assiste le Parlement et le Gouvernement dans le contrôle de l'exécution des lois de finances et l'évaluation des politiques publiques ; elle certifie la régularité des comptes publics."),
        ],
        [
            "Elle contrôle l'État, les établissements publics et la Sécurité sociale ; les chambres régionales des comptes contrôlent les collectivités locales.",
            "Son rapport public annuel, très attendu, pointe les dépenses mal maîtrisées et suit la mise en œuvre de ses recommandations.",
            "Ses magistrats sont inamovibles, gage de leur indépendance.",
            "Elle juge aussi les gestionnaires publics en cas de faute grave dans la gestion des fonds.",
        ],
        [
            new("1807", "Création par Napoléon Ier."),
            new("1982", "Création des chambres régionales des comptes, avec la décentralisation."),
            new("2008", "Son rôle d'évaluation des politiques publiques entre dans la Constitution."),
        ]);

    public static readonly Institution Cese = new(
        "cese", "Conseil économique, social et environnemental", "Palais d'Iéna, Paris",
        "L'assemblée de la société civile : syndicats, entreprises, associations y donnent leur avis sur les grands sujets économiques, sociaux et environnementaux.",
        [
            new("Art. 69", "Il donne son avis sur les projets de loi, d'ordonnance ou de décret dont il est saisi par le Gouvernement ; il peut être saisi par voie de pétition."),
            new("Art. 70", "Il peut être consulté sur tout problème de caractère économique, social ou environnemental, et sur les lois de programmation."),
            new("Art. 71", "Sa composition est fixée par une loi organique ; il ne peut compter plus de 233 membres."),
        ],
        [
            "Ses membres représentent les salariés, les entreprises, l'agriculture, les associations et la protection de l'environnement.",
            "Une pétition signée par au moins 150 000 personnes de 16 ans ou plus l'oblige à se prononcer sur le sujet.",
            "Il organise aussi des conventions citoyennes, comme celle sur le climat (2019-2020) ou sur la fin de vie (2022-2023).",
        ],
        [
            new("1925", "Création du Conseil national économique."),
            new("1958", "Il devient le Conseil économique et social de la Ve République."),
            new("2008", "Il est ouvert aux questions environnementales et peut être saisi par pétition."),
            new("2021", "Réforme : moins de membres, conventions citoyennes et seuil de pétition abaissé."),
        ]);

    public static readonly Institution RightsDefender = new(
        "defenseur-des-droits", "Défenseur des droits", "Autorité administrative indépendante",
        "Une autorité indépendante que toute personne peut saisir gratuitement si elle s'estime lésée par un service public, victime de discrimination, ou pour défendre les droits d'un enfant.",
        [
            new("Art. 71-1", "Il veille au respect des droits et libertés par les administrations et les organismes chargés d'un service public ; toute personne peut le saisir. Il est nommé par le président de la République pour six ans, non renouvelables."),
        ],
        [
            "Ses cinq missions : relations avec les services publics, lutte contre les discriminations, droits de l'enfant, déontologie des forces de sécurité, protection des lanceurs d'alerte.",
            "La saisine est gratuite : par formulaire en ligne, par courrier ou auprès de ses délégués présents dans tous les départements.",
            "Il peut proposer une médiation, adresser des recommandations ou présenter des observations devant les tribunaux.",
        ],
        [
            new("1973", "Création du Médiateur de la République."),
            new("2008", "La révision constitutionnelle crée le Défenseur des droits."),
            new("2011", "Il remplace le Médiateur, la Défenseure des enfants, la HALDE et la Commission de déontologie de la sécurité."),
        ]);

    public static readonly Institution EuropeanParliament = new(
        "parlement-europeen", "Parlement européen", "Strasbourg et Bruxelles",
        "La seule institution de l'Union élue directement par les citoyens : 720 députés européens, dont 81 élus en France en 2024.",
        [
            new("Art. 88-1", "La République participe à l'Union européenne, constituée d'États qui ont choisi librement d'exercer en commun certaines de leurs compétences."),
            new("Art. 88-4", "Le Gouvernement soumet au Parlement français les projets d'actes européens ; les assemblées peuvent adopter des résolutions européennes."),
            new("Art. 88-6", "L'Assemblée nationale et le Sénat peuvent contester un acte européen qui ne respecterait pas le principe de subsidiarité."),
        ],
        [
            "Élu pour cinq ans ; les dernières élections ont eu lieu en juin 2024.",
            "Il adopte la plupart des lois européennes avec le Conseil de l'Union européenne et vote le budget de l'Union.",
            "Il élit le président de la Commission européenne et peut renverser la Commission par une motion de censure.",
            "Les grandes sessions plénières se tiennent à Strasbourg, les commissions travaillent à Bruxelles.",
        ],
        [
            new("1952", "Assemblée commune de la Communauté européenne du charbon et de l'acier."),
            new("1979", "Première élection au suffrage universel direct ; Simone Veil devient sa présidente."),
            new("2009", "Le traité de Lisbonne en fait un colégislateur à part entière."),
            new("2024", "Élection de 720 députés européens."),
        ]);

    public static IReadOnlyList<Institution> All { get; } =
        [President, Government, StateCouncil, CourtOfAudit, Cese, RightsDefender, EuropeanParliament];
}
