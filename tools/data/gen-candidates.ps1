$ErrorActionPreference = 'Stop'
$ua = "PoliteiaApp/1.0 (educational)"
function P($theme, $topic, $title, $desc, $url) { [ordered]@{ theme = $theme; topic = $topic; title = $title; description = $desc; sourceUrl = $url } }

# Enjeux OpinionWay (doivent correspondre exactement à Data/issues.json)
$PA = "Le pouvoir d'achat"; $SAN = "Le système de santé"; $SEC = "La sécurité"; $DET = "La dette et les déficits"
$RET = "Les retraites"; $IMM = "L'immigration"; $EDU = "L'éducation et la formation"; $FIS = "La fiscalité"
$EMP = "L'emploi"; $INE = "Les inégalités sociales"; $ENV = "L'environnement"; $LOG = "Le logement"
$MON = "Le rôle de la France dans le monde"; $IA = "L'intelligence artificielle"; $EUR = "La construction européenne"

# Electorats de l'enquête
$gLFI = "La France insoumise"; $gPS = "Parti socialiste"; $gECO = "Les Écologistes"; $gMAJ = "Majorité présidentielle"
$gLR = "Les Républicains"; $gRN = "Rassemblement national"

# --- Sources officielles
$epP = "https://www.edouardphilippe.fr/priorites/pour-une-france-plus-prospere"
$epS = "https://www.edouardphilippe.fr/priorites/pour-une-france-plus-sure"
$epC = "https://www.edouardphilippe.fr/priorites/pour-une-france-plus-conquerante"
$epE = "https://www.edouardphilippe.fr/priorites/pour-une-france-plus-attentive-a-ses-enfants"
$narco = "https://horizonsleparti.fr/le-plan-dedouard-philippe-contre-le-narcotrafic/"
$at = "https://attalpresident.fr/programme"
$br = "https://www.avecretailleau.fr/projet/theme"
$nfp = "https://melenchon2027.fr/wp-content/uploads/2026/04/PROGRAMME-FRONT-POPULAIRE.pdf"
$rur = "https://melenchon2027.fr/programme/plans-thematiques/ruralite/"
$pp = "https://place-publique.eu/document/3Ari5O0s5O1L4iK1uyUhI0/pp-acte-un.pdf"
$pcf = "https://www.pcf.fr"
$eco = "https://lesecologistes.fr/document/6U1S2oqef5fsSsPej3SkeR/vf2-1307-programme.pdf"
$dlf = "https://www.debout-la-france.fr/projet"
$lo = "https://www.lutte-ouvriere.org/portail/brochures/meeting-26-septembre-2026-discours-nathalie-arthaud-197446.html"
$rn22 = "https://mlafrance.fr/programme"
$ne = "https://www.unenouvelleenergie.fr/notre-programme"

$defs = @(
 @{ id="edouard-philippe"; wiki="Édouard Philippe"; party="Horizons"; o="Center"; el=$gMAJ; verified=$true
    summary="Ancien Premier ministre, président d'Horizons. Candidat déclaré depuis septembre 2024."; program="https://www.edouardphilippe.fr/programme"; proposals=@(
   (P $PA "SMIC" "Environ 1 000 € de plus par an au SMIC" "Pour deux heures travaillées de plus par semaine, et hausse du salaire net par un rééquilibrage du financement de la protection sociale." $epP),
   (P $PA "Famille" "Allocation familiale unique de 350 € dès le premier enfant" "Fusion des dispositifs existants, dégressive avec le revenu." $epE),
   (P $SEC "Justice" "Peines planchers et courtes peines" "Peines planchers pour les infractions graves et courtes peines dès la première infraction." $epS),
   (P $SEC "Narcotrafic" "État d'urgence narco" "Perquisitions administratives et reconnaissance faciale ; régime pénal des grands trafiquants aligné sur celui des terroristes." $narco),
   (P $SEC "Narcotrafic" "Pouvoirs de fermeture pour les maires" "Les maires peuvent fermer des établissements ; les polices municipales peuvent sanctionner l'usage de stupéfiants." $narco),
   (P $DET $null "Déficit ramené à 2 % du PIB" "Ramener le déficit de plus de 5 % à 2 % du PIB à la fin du quinquennat : effort à 50 % sur les dépenses sociales, 25 % sur l'État et les collectivités, 25 % par la croissance." $epP),
   (P $DET $null "Plus de 250 000 postes de fonctionnaires en moins" "Réduction des effectifs de la fonction publique sur le quinquennat." $epP),
   (P $RET $null "Retraite à 65 ans et 45 ans de cotisation" "Porter progressivement l'âge de départ à 65 ans et la durée de cotisation à 45 ans en moins de dix ans ; un Français sur trois pourrait partir avant 65 ans." $epP),
   (P $IMM $null "Diviser par deux l'immigration" "Quotas migratoires et suspension du regroupement familial pendant le quinquennat ; aligner les allocations versées aux étrangers sur la moyenne européenne." $epS),
   (P $IMM "Outre-mer" "Supprimer le droit du sol à Mayotte" "Et suspendre l'enregistrement des demandes d'asile à Mayotte, en Guyane et en Guadeloupe." $epS),
   (P $EDU $null "+20 % pour la rémunération des enseignants" "Sur le quinquennat, pour la porter au moins au niveau de la moyenne européenne." $epE),
   (P $EDU $null "Téléphones interdits à l'école et au collège" "Interdiction stricte, confiscation immédiate et restitution aux parents." $epE),
   (P $FIS "Entreprises" "50 Md€ de baisses d'impôts de production" "Financées par 50 Md€ d'aides publiques improductives en moins ; pas de nouvel impôt ni de nouvelle norme sur le quinquennat." $epP),
   (P $EMP "Temps de travail" "Sortir des 35 heures" "Fixer librement le temps de travail ; zéro cotisation patronale et exonération d'impôt sur le revenu au-delà de la 37e heure." $epP),
   (P $ENV "Énergie" "8 EPR supplémentaires" "Lancer 8 EPR en plus des 6 déjà prévus et électrifier massivement l'économie." $epC),
   (P $LOG "Famille" "Prêt à taux zéro pour chaque naissance" "Pour faciliter le déménagement des familles qui s'agrandissent." $epE),
   (P $MON "Défense" "250 000 réservistes" "Passer de 45 000 à 250 000 réservistes et de 3 000 à 50 000 places annuelles de service militaire volontaire." $epS),
   # Programme présenté le 18/11/2026.
   (P $IA "Calcul" "Des « zones d'accélération de l'IA »" "Faire de la France le leader européen de la puissance de calcul et des centres de données." "https://www.edouardphilippe.fr/programme/intelligence-artificielle"),
   (P $IA "Services publics" "Un grand plan IA pour les services publics" "Transformer les services publics grâce à l'intelligence artificielle." "https://www.edouardphilippe.fr/programme/intelligence-artificielle"),
   (P $EUR "Numérique" "Un pacte européen de puissance numérique" "Avec une priorité européenne dans l'achat technologique." "https://www.edouardphilippe.fr/programme/intelligence-artificielle")) },

 @{ id="gabriel-attal"; wiki="Gabriel Attal"; party="Renaissance"; o="Center"; el=$gMAJ; verified=$true
    summary="Secrétaire général de Renaissance, ancien Premier ministre. Candidat déclaré depuis le 22 mai 2026."; program=$at; proposals=@(
   (P $DET $null "Zéro déficit en 10 ans maximum" "Maîtriser d'abord les dépenses sociales (retraites, santé), « sans tabou de dépense », tout en finançant trois priorités : éducation, écologie, défense." "$at/dette-de-letat"),
   (P $IMM $null "Immigration à points" "Modèle inspiré du Canada : offre d'emploi stable, logement, maîtrise du français, respect de nos valeurs ; privilégier l'immigration de travail au regroupement familial." "$at/frontieres"),
   (P $EDU $null "Moins de 20 élèves par classe en primaire" "Comme dans les meilleurs systèmes éducatifs européens." "$at/education"),
   (P $EDU "Numérique" "Réseaux sociaux interdits aux moins de 15 ans" "Pour protéger les enfants de l'addiction numérique." "$at/education"),
   (P $EDU $null "Rétablir le « Choc des savoirs »" "Une des premières décisions du quinquennat." "$at/education"),
   (P $EMP "Temps de travail" "Supprimer le plafond de 220 heures supplémentaires" "Suppression du plafond annuel d'heures supplémentaires par salarié." "$at/travail-salaires"),
   (P $EMP "Temps de travail" "Semaine de quatre jours" "Promouvoir la semaine en quatre jours à volume d'heures mensuel constant." "$at/travail-salaires"),
   (P $EMP "Droit du travail" "Une « Constitution du travail »" "Réécrire le Code du travail (11 000 articles) autour de quelques principes essentiels." "$at/travail-salaires"),
   (P $EMP "Industrie" "Taxes ciblées sur les produits chinois vendus à perte" "Taxes à l'importation sur l'acier, les voitures électriques et les panneaux solaires ; investissements chinois interdits dans les infrastructures sensibles." "$at/frontieres"),
   (P $ENV "Climat" "Tripler le rythme de baisse des émissions" "Passer de 1,8 % à 5 % de réduction des émissions par an d'ici 2030." "$at/dette-ecologique"),
   (P $IA "Formation" "Formation universelle à l'IA" "Formation obligatoire et exigeante à l'IA, du primaire à la reconversion professionnelle." "$at/intelligence-artificielle"),
   (P $IA "Souveraineté" "Maîtriser toute la chaîne de l'IA" "Énergie, centres de données et soutien aux acteurs européens comme Mistral." "$at/intelligence-artificielle"),
   # Mise à jour du 19/11/2026 : pages « mesures » du site de campagne.
   (P $SEC "Justice" "Recruter 3 000 magistrats et greffiers" "Pour raccourcir les délais de jugement." "$at/mesures/trois-mille-magistrats-greffiers"),
   (P $SEC "Violences sexuelles" "Perpétuité réelle pour les prédateurs sexuels en série" "Sans aménagement possible, pour les auteurs de viols en série et les prédateurs sexuels les plus dangereux." "$at/mesures/perpetuite-reelle-predateurs"),
   (P $SAN "Accès aux soins" "Un assistant médical IA pour chaque Français" "En appui des médecins, sans les remplacer, pour obtenir un premier conseil et être mieux orienté." "$at/mesures/assistant-medical-ia"),
   (P $DET "Sécurité sociale" "Sécurité sociale à l'équilibre en 2032" "Avant la fin du quinquennat ; l'équilibre de l'ensemble des comptes publics est visé en 2037." "$at/mesures/equilibre-securite-sociale"),
   (P $RET "Épargne" "La moitié de l'intéressement fléchée vers l'épargne retraite" "Fléchage obligatoire de 50 % de l'intéressement et de la participation vers des plans d'épargne retraite." "$at/mesures/interessement-vers-epargne-retraite"),
   (P $FIS $null "Aucune hausse d'impôts pendant cinq ans" "Le redressement des comptes passe par 150 milliards d'euros d'économies, pas par les impôts." "$at/mesures/aucune-hausse-impots"),
   (P $FIS "Entreprises" "Une loi fixant les règles fiscales pour dix ans" "Loi de programmation économique, fiscale et énergétique votée dès 2027 ; pérennité du crédit d'impôt recherche et du pacte Dutreil." "$at/mesures/loi-de-stabilite-fiscale"),
   (P $PA "Familles" "Défiscaliser les pensions alimentaires" "Les pensions reçues pour les enfants sortent du revenu imposable du parent qui en a la charge." "$at/mesures/defiscaliser-pensions-alimentaires"),
   (P $INE "Familles monoparentales" "Une carte « famille monoparentale »" "Sur le modèle de la carte famille nombreuse : avantages sur les transports, les loisirs, la culture, les vacances et la garde d'enfants." "$at/mesures/carte-famille-monoparentale"),
   (P $MON "Défense" "Un dôme de fer européen contre les missiles et les drones" "Construit avec une coalition de pays volontaires (Italie, Espagne, Pologne, Royaume-Uni…)." "$at/mesures/dome-de-fer-europeen"),
   (P $MON "Défense" "Diviser par deux la dépendance militaire hors d'Europe" "Par des coopérations industrielles européennes sur les équipements militaires." "$at/mesures/diviser-par-deux-dependance-militaire"),
   (P $EUR "Défense" "Préférence européenne dans les achats de défense" "Dès le premier budget, et défendue au Conseil européen comme condition des financements communs." "$at/mesures/preference-europeenne-defense"),
   (P $EUR "Commerce" "Refuser le traité Mercosur en l'état" "Et exiger des clauses miroir systématiques dans les accords commerciaux." "$at/mesures/refuser-mercosur")) },

 @{ id="bruno-retailleau"; wiki="Bruno Retailleau"; party="Les Républicains"; o="Right"; el=$gLR; verified=$true
    summary="Président des Républicains, désigné candidat du parti. Projet en 120 mesures (justice, sécurité et santé « à venir »)."; program="https://www.avecretailleau.fr/projet"; proposals=@(
   (P $PA "Salaires" "500 € de pouvoir d'achat par an pour les salariés" "Financé par un ensemble de mesures sur le travail évalué à au moins 30 Md€ par an." "$br/travail"),
   (P $PA "Énergie" "Factures d'électricité en baisse de 5 à 10 %" "À partir de 2030, grâce à un contrat pour différence stabilisant le prix." "$br/electricite"),
   (P $DET $null "Règle d'or budgétaire" "Inscrire une contrainte d'équilibre budgétaire." "$br/comptes-publics"),
   (P $DET $null "197 Md€ d'effort, dont 146 Md€ pour le déficit" "Dont 56 Md€ par un meilleur fonctionnement de l'État et 32 Md€ par la réduction de son périmètre." "$br/comptes-publics"),
   (P $RET $null "Départ possible à 63 ans, taux plein à 65 ans" "Départ anticipé possible dès 63 ans, taux plein garanti à 65 ans." "$br/retraites"),
   (P $RET $null "Supprimer la borne des 67 ans" "Mesure présentée comme bénéficiant notamment aux femmes." "$br/retraites"),
   (P $RET "Capitalisation" "Un capital retraite pour chaque salarié" "Doter chaque salarié d'une épargne retraite, en complément de la répartition." "$br/retraites"),
   (P $IMM $null "Fin du droit du sol et quotas migratoires" "Quotas fixés par la loi ; immigration soumise à référendum." "$br/institutions"),
   (P $IMM "Prestations" "Prestations sociales après 5 ans de résidence" "Réserver les aides sociales aux étrangers résidant et travaillant en France depuis au moins cinq ans." "$br/institutions"),
   (P $EDU $null "1 000 écoles autonomes dans le public" "Et rendre aux familles la liberté de choisir l'école de leurs enfants." "$br/education"),
   (P $EMP "Temps de travail" "Heures supplémentaires sans cotisations" "Exonération totale de cotisations sociales sur les heures supplémentaires." "$br/travail"),
   (P $EMP "Chômage" "Durée d'indemnisation chômage réduite" "Et allocations plafonnées." "$br/travail"),
   (P $INE "Prestations" "Aides sociales plafonnées à 70 % du SMIC" "Via un compte social unique." "$br/travail"),
   (P $ENV "Énergie" "Centrales nucléaires prolongées jusqu'à 80 ans" "Construire les EPR2 dans les coûts et délais ; fin des subventions aux nouvelles éoliennes." "$br/electricite"),
   (P $LOG $null "450 000 logements mis en chantier par an" "Procédures ramenées de 7 à 3 ans, 9 000 € par logement construit versés aux communes, normes de construction gelées pendant 10 ans." "$br/logement"),
   (P $LOG "Location" "Fin de l'encadrement des loyers" "Et levée des restrictions de location liées au DPE pour remettre environ 150 000 logements sur le marché." "$br/logement"),
   (P $EUR "Souveraineté" "Clause de sauvegarde nationale face au droit européen" "Permettre à la France de déroger aux règles européennes contraires à ses choix, notamment migratoires." "$br/institutions")) },

 @{ id="xavier-bertrand"; wiki="Xavier Bertrand"; party="Nous France"; o="Right"; el=$gLR; verified=$false
    summary="Président de la région Hauts-de-France. Propositions détaillées non lisibles sur le site de son mouvement."; program="https://www.nousfrance.fr/programme/"; proposals=@() },

 @{ id="marine-le-pen"; wiki="Marine Le Pen"; party="Rassemblement national"; o="FarRight"; el=$gRN; verified=$false
    summary="Députée du Pas-de-Calais, ancienne présidente du Rassemblement national. Candidate déclarée depuis le 7 juillet 2026. Elle a présenté un contre-budget en octobre 2026 (140 Md€ d'économies d'ici 2032, selon le RN) et une réforme des retraites le 17 novembre 2026. Les propositions ci-dessous restent celles du programme 2022, seul document officiel que nous avons pu consulter."; program="https://rassemblementnational.fr"; proposals=@(
   (P $PA "Énergie" "TVA à 5,5 % sur l'énergie" "Programme 2022 : baisser la TVA de 20 % à 5,5 % sur les carburants, le fioul, le gaz et l'électricité." $rn22),
   (P $SAN $null "Plan d'urgence de 20 Md€ pour la santé" "Programme 2022." $rn22),
   (P $SEC "Justice" "Rétablir les peines planchers" "Programme 2022." $rn22),
   (P $SEC "Prisons" "85 000 places de prison" "Programme 2022 : objectif fixé pour 2027." $rn22),
   (P $RET $null "Retraite à 60 ans pour les carrières longues" "Programme 2022 : départ à 60 ans pour ceux ayant commencé à travailler avant 20 ans, avec 40 annuités. Position actualisée le 17 novembre 2026 : de 60 à 62 ans selon l'âge d'entrée dans la vie active." $rn22),
   (P $RET $null "Réindexer les retraites sur l'inflation" "Programme 2022." $rn22),
   (P $IMM $null "Référendum sur l'immigration" "Programme 2022 : arrêter l'immigration incontrôlée par référendum." $rn22),
   (P $MON "Défense" "Budget de la défense à 55 Md€" "Programme 2022 : objectif fixé pour 2027." $rn22)) },

 @{ id="eric-zemmour"; wiki="Éric Zemmour"; party="Reconquête"; o="FarRight"; el=$null; verified=$true
    summary="Président de Reconquête, candidat en 2022 (7,07 %). Candidat déclaré depuis le 17 septembre 2026 sur BFMTV, candidature confirmée sur TF1 le 10 novembre. Son site de campagne présente cinq priorités ; il n'y figure pas encore de programme détaillé."; program="https://www.ericzemmour.fr/priorites"; proposals=@(
   (P $PA "Salaires" "10 % de hausse de revenus par la suppression de la CSG" "Pour tous les actifs." "https://www.ericzemmour.fr/priorites"),
   (P $PA "Carburants" "40 centimes de baisse de taxes sur les carburants" $null "https://www.ericzemmour.fr/priorites"),
   (P $SAN "Accès aux soins" "Agir contre les déserts médicaux" "Et « rendre le pouvoir aux soignants à l'hôpital »." "https://www.ericzemmour.fr/priorites"),
   (P $SEC "Justice" "Peines planchers et fin de l'excuse de minorité" "Avec la fin des aménagements de peine et une loi anti-casseurs." "https://www.ericzemmour.fr/priorites"),
   (P $SEC "Prisons" "100 000 places de prison en 24 mois" "Amendes prélevées sur les salaires et les aides sociales." "https://www.ericzemmour.fr/priorites"),
   (P $IMM $null "« Immigration négative »" "Arrêter l'immigration légale et illégale ; « remigrer les étrangers en situation irrégulière, délinquants et chômeurs de longue durée »." "https://www.ericzemmour.fr/priorites"),
   (P $IMM "Préférence nationale" "Réserver des aides sociales aux Français" "Aides sociales non contributives, allocations familiales et logement social." "https://www.ericzemmour.fr/priorites"),
   (P $IMM "AME" "Supprimer l'Aide médicale d'État" $null "https://www.ericzemmour.fr/priorites"),
   (P $EDU "École" "Fin du collège unique" "Avec des examens exigeants à chaque cycle et un recentrage sur les savoirs fondamentaux." "https://www.ericzemmour.fr/priorites"),
   (P $FIS "Patrimoine" "Supprimer les droits de succession et l'impôt sur la fortune" $null "https://www.ericzemmour.fr/priorites")) },

 @{ id="jean-luc-melenchon"; wiki="Jean-Luc Mélenchon"; party="La France insoumise"; o="FarLeft"; el=$gLFI; verified=$true
    summary="Candidat pour la quatrième fois. Programme : L'Avenir en commun (en réactualisation) et le programme du Nouveau Front populaire (2024), publiés sur son site de campagne."; program="https://melenchon2027.fr/programme/decouvrir/"; proposals=@(
   (P $PA "SMIC" "SMIC à 1 600 € net" "Et hausse de 10 % du point d'indice des fonctionnaires ; salaires indexés sur l'inflation." $nfp),
   (P $PA "Prix" "Blocage des prix de première nécessité" "Bloquer par décret les prix de l'alimentation, de l'énergie et des carburants ; gratuité des premiers kWh." $nfp),
   (P $SAN "Déserts médicaux" "Réguler l'installation des médecins" "Dans les déserts médicaux, avec un plan pluriannuel de recrutement des soignants." $nfp),
   (P $SAN "Accès aux soins" "Urgences à moins de 30 minutes" "Garantir l'accès aux urgences à moins de trente minutes de chaque Français." $rur),
   (P $SEC "Police" "Rétablir la police de proximité" "Et renforcer la police judiciaire et les unités chargées du narcotrafic." $nfp),
   (P $RET $null "Retraite à 60 ans" "Réaffirmer le droit à la retraite à 60 ans et abroger immédiatement la réforme portant l'âge de départ à 64 ans." $nfp),
   (P $RET $null "Retraites indexées sur les salaires" "Et minimum contributif porté au niveau du SMIC." $nfp),
   (P $IMM $null "Abroger les lois asile et immigration" "Régulariser travailleurs, étudiants et parents d'enfants scolarisés ; carte de séjour de dix ans comme titre de référence." $nfp),
   (P $EDU $null "15 minutes maximum de transport scolaire" "Limiter les temps de transport scolaire en zone rurale." $rur),
   (P $FIS $null "ISF renforcé et impôt sur le revenu à 14 tranches" "Rétablir un ISF avec volet climatique, supprimer la flat tax, rendre la CSG progressive." $nfp),
   (P $EMP "Temps de travail" "35 heures effectives, 32 heures dans les métiers pénibles" "Rétablir la durée effective de 35 heures et passer immédiatement aux 32 heures dans les métiers pénibles ou de nuit." $nfp),
   (P $INE "Pauvreté" "Garantie d'autonomie" "Compléter les revenus des ménages sous le seuil de pauvreté, dès 18 ans." $nfp),
   (P $ENV "Rénovation" "Isoler au moins 700 000 logements par an" "Objectif du plan thématique « ruralités »." $rur),
   (P $LOG $null "200 000 logements publics par an" "Pendant cinq ans, et encadrement obligatoire des loyers dans les zones tendues." $nfp),
   (P $EUR $null "Refuser le pacte de stabilité budgétaire" "Et instaurer un protectionnisme écologique et social aux frontières de l'Europe." $nfp)) },

 @{ id="raphael-glucksmann"; wiki="Raphaël Glucksmann"; party="Place publique"; o="Left"; el=$gPS; verified=$true
    summary="Vainqueur de la primaire sociale-démocrate (11 octobre 2026). Programme : « Acte I » de Place publique (42 chantiers)."; program="https://place-publique.eu/pages/69jA2SKIG5udlNX7wI3dmc/le-projet"; proposals=@(
   (P $PA "SMIC" "SMIC à 1 600 € net en deux ans" "Et conférences salariales dans les métiers précaires et pénibles." $pp),
   (P $SAN "Sécurité sociale" "Vers une Sécurité sociale unique" "Fusionner les régimes pour une couverture universelle et plus simple." $pp),
   (P $SAN "Prévention" "Un plan de prévention hors ONDAM" "Sortir la prévention du cadre budgétaire annuel pour la financer sur le long terme ; projets territoriaux de santé." $pp),
   (P $SEC "Justice" "Choc de justice de proximité" "Traiter localement les délits mineurs par la médiation, les travaux d'intérêt général et des sanctions pédagogiques." $pp),
   (P $SEC "Prévention" "Équipes mobiles contre la délinquance" "Programme d'intervention rapide en lien avec la médiation sociale." $pp),
   (P $DET $null "Trajectoire crédible de désendettement" "Assainir durablement les finances publiques tout en assumant un réinvestissement stratégique." $pp),
   (P $RET $null "Abroger la réforme de 2023" "Certains doivent pouvoir partir à 60 ans, d'autres devront travailler davantage ; création d'un Haut Conseil du pilotage des retraites." $pp),
   (P $IMM $null "Abroger la loi immigration de 2024" "Créer des voies légales d'immigration de travail et faciliter la régularisation des travailleurs sans papiers." $pp),
   (P $EDU $null "Moins d'élèves par enseignant en primaire" "Et tutorat à grande échelle sur le temps scolaire." $pp),
   (P $FIS $null "Grand chantier fiscal" "Rééquilibrer la taxation entre le travail, le capital, l'héritage et les retraites." $pp),
   (P $INE "Accès aux droits" "Un référent social unique" "Garant de la continuité des droits tout au long de la vie." $pp),
   (P $ENV "Énergie" "Conforter le rôle du nucléaire" "Construire à temps de nouvelles unités et indexer une partie de la facture sur le coût de production plutôt que sur le prix de marché." $pp),
   (P $LOG $null "Fonds national pour le foncier" "Aider les collectivités à acquérir du foncier pour du logement abordable." $pp),
   (P $MON "Défense" "Étendre la dissuasion nucléaire à l'UE" "Proposer aux partenaires européens d'en bénéficier, la France gardant la décision d'emploi." $pp),
   (P $MON "Solidarité" "Aide au développement à 0,7 % du RNB" "Programmation budgétaire annuelle pour y parvenir progressivement." $pp),
   (P $IA "Souveraineté" "Agence industrielle du numérique et de l'IA" "Financée par France 2030, la BPI et une hausse ciblée de la taxe GAFAM ; IA souveraine et données ouvertes." $pp),
   (P $EUR "Défense" "Fonds européen de défense de 500 Md€" "Financé par un emprunt commun, réservé aux productions européennes." $pp)) },

 @{ id="fabien-roussel"; wiki="Fabien Roussel"; party="Parti communiste français"; o="Left"; el=$null; verified=$false
    summary="Secrétaire national du PCF, maire de Saint-Amand-les-Eaux. Candidat désigné par son parti le 6 septembre 2026, sous le slogan « Vivre ! ». Son site de campagne ne détaille pas encore de mesures : propositions issues du programme de 2022 publié sur pcf.fr, qui peuvent avoir évolué."; program="https://www.fabienroussel2027.fr/"; proposals=@(
   (P $PA "SMIC" "SMIC à 1 600 € net" "Programme 2022 : soit 2 021 € bruts par mois. Le candidat a avancé 1 700 € net en août 2026." "$pcf/objectif_1"),
   (P $PA "Salaires" "+30 % pour les salaires de la fonction publique" "Revalorisation des agents publics." "$pcf/objectif_1"),
   (P $PA "Énergie" "Chèque énergie de 700 € minimum" "Et TVA ramenée à 5,5 % sur l'énergie." "$pcf/objectif_4"),
   (P $SAN "Hôpital" "100 000 emplois à l'hôpital" "Et suppression des franchises et participations forfaitaires." "$pcf/objectif_2"),
   (P $SEC "Police" "Récépissé contre les contrôles au faciès" "Document attestant qu'une personne a déjà été contrôlée." "$pcf/objectif_6"),
   (P $RET $null "Retraite à 60 ans à taux plein" "Pension de 75 % du salaire." "$pcf/objectif_1"),
   (P $RET $null "Pension minimale de 1 200 € net" "Garantie pour tous les retraités." "$pcf/objectif_1"),
   (P $EDU $null "Classes de 15, 20 et 25 élèves maximum" "En maternelle, primaire et secondaire." "$pcf/objectif_2"),
   (P $EDU "Jeunesse" "850 € par mois pour les étudiants" "Allocation garantie pour tous les étudiants." "$pcf/objectif_3"),
   (P $FIS $null "Rétablir l'ISF et tripler son montant" "Impôt sur les sociétés modulé selon l'emploi et l'environnement ; droits de succession plus progressifs." "$pcf/moyen_1"),
   (P $EMP "Temps de travail" "Semaine de 32 heures" "Sans perte de salaire." "$pcf/objectif_1"),
   (P $EMP "Services publics" "500 000 recrutements dans la fonction publique" "Dont hôpitaux, Ehpad, éducation, énergie, justice et police de proximité." "$pcf/objectif_2"),
   (P $EMP "Banques" "Nationaliser BNP-Paribas, Société Générale et Axa" "Pôle financier public orientant le crédit vers l'emploi ; fonds de développement de 250 Md€." "$pcf/moyen_1"),
   (P $INE "Égalité femmes-hommes" "1 Md€ contre les violences sexistes et sexuelles" "Et égalité salariale en six mois dans le public, un an dans le privé." "$pcf/objectif_5"),
   (P $ENV "Énergie" "Au moins six EPR supplémentaires" "Avec 140 Md€ par an pour le climat et 700 000 logements rénovés par an." "$pcf/objectif_4"),
   (P $LOG $null "200 000 logements sociaux par an" "Et 10 Md€ par an pour rénover 700 000 logements." "$pcf/objectif_6"),
   (P $EUR $null "Sortir de la règle des 3 % de déficit" "Et du « carcan austéritaire » du pacte de stabilité européen." "$pcf/moyen_3")) },

 @{ id="marine-tondelier"; wiki="Marine Tondelier"; party="Les Écologistes"; o="Left"; el=$gECO; verified=$true
    summary="Secrétaire nationale des Écologistes. Candidate déclarée depuis le 21 septembre 2026. Programme « Pour une prospérité écologique » adopté en juillet 2026 (550 mesures numérotées)."; program=$eco; proposals=@(
   (P $PA "SMIC" "SMIC à 2 000 € brut par mois dès 2027" "Avec un soutien ciblé aux TPE, PME et associations (baisse du taux réduit d'impôt sur les sociétés et de la taxe sur les salaires)." "$eco#page=55"),
   (P $PA "Énergie" "Découpler le prix de l'électricité de celui des énergies fossiles" "Baisse de la fiscalité sur l'électricité et de la TVA sur l'abonnement, tarification progressive, « contrats pour différence »." "$eco#page=16"),
   (P $PA "Fonctionnaires" "Indexer le point d'indice sur l'inflation" "Pour améliorer les traitements des fonctionnaires." "$eco#page=55"),
   (P $SAN "Accès aux soins" "2 000 nouveaux centres de santé d'ici 2030" "Notamment en zones rurales et quartiers prioritaires, avec généralistes, infirmiers, psychologues, kinésithérapeutes et dentistes." "$eco#page=114"),
   (P $SAN "Dépassements d'honoraires" "Plafonner les dépassements d'honoraires" "Limités à 50 % du tarif de la Sécurité sociale et interdits pour la moitié des ménages les moins aisés." "$eco#page=111"),
   (P $SEC "Police" "Créer une police nationale de proximité" "Rétablir un lien quotidien avec la population et sortir de la « politique du chiffre »." "$eco#page=164"),
   (P $SEC "Contrôle de la police" "Remplacer l'IGPN et l'IGGN par un organisme indépendant" "Contrôle des forces de l'ordre confié à un nouvel organisme indépendant." "$eco#page=165"),
   (P $SEC "Narcotrafic" "Plus de moyens financiers et cyber contre le narcotrafic" "Pour la police et la justice, afin de remonter les circuits financiers." "$eco#page=183"),
   (P $SEC "Drogues" "Légaliser et encadrer le cannabis" "Production, vente et consommation encadrées ; distribution par des structures à but non lucratif ; publicité interdite." "$eco#page=184"),
   (P $DET "Dette" "Stabiliser le niveau de la dette publique" "Trajectoire stable par la justice fiscale ; moins de dette indexée sur l'inflation ; davantage de créanciers nationaux et européens." "$eco#page=68"),
   (P $DET "Finances publiques" "Un « pacte fiscal vert » 2027-2032" "Loi de programmation des finances publiques conciliant transition écologique et engagements européens." "$eco#page=66"),
   (P $RET "Âge de départ" "Abroger la retraite à 64 ans" "Retour immédiat à un âge minimum de 62 ans ; viser 60 ans, d'abord pour les carrières longues et pénibles." "$eco#page=116"),
   (P $RET "Financement" "Financer les retraites par de nouvelles cotisations" "Sur l'épargne salariale, l'intéressement, la participation et les actions gratuites ; +0,2 point de cotisation vieillesse par an." "$eco#page=117"),
   (P $RET "Petites pensions" "Porter les petites retraites au seuil de pauvreté" "Hausse progressive du minimum contributif et de l'ASPA ; réforme des retraites agricoles." "$eco#page=117"),
   (P $IMM "Nationalité" "Droit du sol pour tous les enfants nés en France" "Quelle que soit la situation des parents, y compris à Mayotte ; accès facilité à la nationalité." "$eco#page=178"),
   (P $IMM "Europe" "Créer des voies légales et sécurisées d'immigration" "Révision du Pacte européen sur la migration et l'asile ; répartition des migrants au prorata de la population et de la richesse des pays." "$eco#page=179"),
   (P $IMM "Droits" "Garantir les droits fondamentaux des personnes exilées" "Scolarisation de tous les enfants, accès à l'AME, suppression des délais de carence." "$eco#page=178"),
   (P $EDU "Primaire" "19 élèves par classe en primaire en 2032" "Et 12 élèves en éducation prioritaire (REP et REP+)." "$eco#page=90"),
   (P $EDU "Enseignants" "Salaires des enseignants +15 % en 5 ans" "Ainsi que des personnels administratifs, éducatifs, médico-sociaux et des AESH." "$eco#page=90"),
   (P $EDU "Enseignement privé" "Intégrer les établissements privés au service public de l'éducation" $null "$eco#page=92"),
   (P $FIS "Patrimoine" "Rétablir l'ISF avec un volet climatique" "Plus une taxe Zucman de 2 % au-delà de 100 M€ de patrimoine et une exit tax élargie." "$eco#page=66"),
   (P $FIS "TVA" "TVA verte" "Taux réduits sur les biens de première nécessité et les produits écologiques ; relevés sur le luxe et les produits nocifs (ultra-transformés, vols intérieurs…)." "$eco#page=67"),
   (P $FIS "Capital" "Taxer plus fortement le capital que le travail" $null "$eco#page=68"),
   (P $EMP "Temps de travail" "32 heures dans les métiers pénibles ou de nuit" "Sans perte de salaire, en conditionnant les aides aux entreprises ; compte épargne-temps universel." "$eco#page=57"),
   (P $EMP "Chômage" "Garantie d'emploi pour les chômeurs de 55 ans" "En étendant le dispositif Territoires zéro chômeur de longue durée." "$eco#page=57"),
   (P $EMP "Climat" "Congé climatique de 5 jours par an" "Face aux températures extrêmes ou aux catastrophes climatiques." "$eco#page=57"),
   (P $INE "Minima sociaux" "Remplacer le RSA par une « garantie d'autonomie »" "Montant porté à 50 % du SMIC net, ouvert dès 18 ans aux personnes fiscalement indépendantes, sans les 15 heures d'activité obligatoires." "$eco#page=119"),
   (P $INE "Aides au logement" "APL revalorisées de 10 %" "Avec un mécanisme empêchant leur répercussion sur les loyers." "$eco#page=119"),
   (P $INE "Salaires" "Écart de salaires limité de 1 à 20 en entreprise" "Entre la rémunération des dirigeants et le salaire médian de l'entreprise." "$eco#page=55"),
   (P $ENV "Nucléaire" "Planifier la sortie du nucléaire" "Fin des programmes EPR-2 et SMR ; arrêt progressif du parc étalé sur une vingtaine d'années." "$eco#page=17"),
   (P $ENV "Énergies renouvelables" "44 % d'électricité renouvelable en 2030" "Loi de programmation énergie-climat et révision de la PPE3." "$eco#page=16"),
   (P $ENV "Chauffage" "Fin des chauffages au fioul en 2032" $null "$eco#page=21"),
   (P $LOG "Loyers" "Généraliser l'encadrement des loyers" "À toutes les villes universitaires, avec des amendes alourdies et une garantie universelle des loyers." "$eco#page=20"),
   (P $LOG "Rénovation" "500 000 rénovations performantes par an" "Pour sortir un million de personnes par an de la précarité énergétique ; travaux pris en charge pour les propriétaires modestes." "$eco#page=21"),
   (P $LOG "Logements vacants" "Utiliser le droit de réquisition des logements vacants" $null "$eco#page=20"),
   (P $MON "Défense" "Un commandement militaire européen intégré" "Sous la tutelle du Conseil de l'UE, sans pouvoir mobiliser directement les armées nationales." "$eco#page=195"),
   (P $MON "Ukraine" "140 Md€ d'avoirs russes gelés pour l'Ukraine" "Affectés aux réparations de guerre et au remboursement du prêt européen." "$eco#page=197"),
   (P $MON "Ukraine" "Stopper les importations de gaz, d'uranium et d'engrais russes" "Ainsi que biélorusses." "$eco#page=197"),
   (P $IA "Régulation" "« IA Act II » avec un droit au retrait de l'IA" "Droit de refuser l'IA dans les logiciels, régulation renforcée des grands modèles, puce IA européenne." "$eco#page=82"),
   (P $IA "Data centers" "Encadrer l'implantation des data centers" "Fin de l'exemption d'étude d'impact, seuils maximaux, planification de leur consommation d'électricité et d'eau." "$eco#page=82"),
   (P $EUR "Institutions" "Un « saut fédéral » européen" "Vote à la majorité qualifiée à la place du veto national (droits fondamentaux, protection sociale, fiscalité, politique étrangère)." "$eco#page=190"),
   (P $EUR "Budget" "Budget européen à 2 % du PIB en 2035" "Puis 5 % en 2050." "$eco#page=190"),
   (P $EUR "Climat" "Refuser l'extension du marché carbone aux particuliers" $null "$eco#page=18")) },

 @{ id="nathalie-arthaud"; wiki="Nathalie Arthaud"; party="Lutte ouvrière"; o="FarLeft"; el=$null; verified=$true
    summary="Porte-parole de Lutte ouvrière. Revendications présentées comme « objectifs de lutte » plutôt que promesses électorales."; program="https://www.nathalie-arthaud.info"; proposals=@(
   (P $PA "SMIC" "SMIC à 2 200 € net" "Minimum présenté comme nécessaire pour vivre dignement." $lo),
   (P $PA "Salaires" "Échelle mobile des salaires" "Indexer salaires, pensions et allocations sur les prix." $lo),
   (P $EMP "Temps de travail" "Répartir le travail sans perte de salaire" "Partager le travail entre tous plutôt que licencier." $lo),
   (P $EMP "Licenciements" "Interdiction des licenciements" "« On ne licencie personne »." $lo)) },

 @{ id="nicolas-dupont-aignan"; wiki="Nicolas Dupont-Aignan"; party="Debout la France"; o="Right"; el=$null; verified=$false
    summary="Président de Debout la France, candidat en 2012, 2017 et 2022. Programme en cours d'actualisation pour 2027 : certaines pages datent du programme précédent."; program="https://www.debout-la-france.fr/notre-projet/"; proposals=@(
   (P $PA "Salaires" "+8 % de salaire net jusqu'à 3 SMIC" "L'équivalent d'un 13e mois, financé par la baisse des cotisations salariales." "$dlf/economie-travail/"),
   (P $SAN "Hôpital" "10 000 lits de réanimation" "Doubler le nombre de lits de réanimation en cinq ans." "$dlf/sante/"),
   (P $SEC "Police" "10 000 policiers et gendarmes de plus" "En cinq ans, plus 10 000 douaniers et policiers aux frontières." "$dlf/securite/"),
   (P $SEC "Prisons" "40 000 nouvelles places de prison" "Et 20 000 surveillants supplémentaires." "$dlf/securite/"),
   (P $DET $null "130 Md€ d'économies sur 5 ans" "Ramener le déficit sous 3 % du PIB." "$dlf/economie-travail/"),
   (P $RET $null "Maintenir l'âge de départ actuel" "Garder l'âge minimum et la durée de cotisation aux niveaux actuels ; financer par l'emploi et la politique familiale." "$dlf/retraites/"),
   (P $RET $null "Pensions indexées au minimum sur l'inflation" "Fin des périodes de gel des pensions." "$dlf/retraites/"),
   (P $IMM "Frontières" "Sortir de Schengen et 10 000 agents aux frontières" "Rétablir le contrôle aux frontières nationales." "$dlf/immigration-et-assimilation/"),
   (P $EMP "Temps de travail" "Heures supplémentaires défiscalisées" "Au-delà de 1 607 heures par an, dans la limite de 100 heures." "$dlf/economie-travail/"),
   (P $ENV "Énergie" "Nucléaire à 70 % minimum de l'électricité" "Et redéploiement des soutiens au solaire et à l'éolien vers l'isolation et le nucléaire." "$dlf/environnement/"),
   (P $LOG "Accession" "Prêt à taux zéro élargi" "Relever le plafond du PTZ de 100 000 €." "$dlf/logement/"),
   (P $MON "Défense" "Défense à 2,5 % du PIB" "Et sortie du commandement intégré de l'OTAN." "$dlf/defense/")) },

 @{ id="natacha-polony"; wiki="Natacha Polony"; party="Sans parti (revue L'Audace !)"; o="Other"; el=$null; verified=$false
    summary="Journaliste et essayiste, directrice de la revue L'Audace !. Candidate déclarée depuis le 14 octobre 2026, sous le slogan « Nous sommes la France »."; program=$null; proposals=@() },

 # Candidatures déclarées recensées par fr.wikipedia.org/wiki/Candidatures_à_l'élection_présidentielle_française_de_2027
 @{ id="david-lisnard"; wiki="David Lisnard"; party="Nouvelle Énergie"; o="Right"; el=$null; verified=$true
    summary="Maire de Cannes, président de l'Association des maires de France (réélu le 25 novembre 2026), fondateur de Nouvelle Énergie. Candidat déclaré depuis le 31 mars 2026, date de son départ des Républicains ; il reste favorable à une primaire de la droite."; program="https://www.unenouvelleenergie.fr/notre-programme/"; proposals=@(
   (P $EDU "École" "Supprimer la carte scolaire et créer un chèque-éducation" "Libre choix de l'école, garanti par la transparence des résultats et l'instauration progressive d'un chèque-éducation." "$ne/education/"),
   (P $EDU "Enseignants" "+20 % de rémunération des enseignants en cinq ans" "Conditionnée à une réorganisation : autonomie accrue, présence renforcée dans l'établissement, formation continue obligatoire." "$ne/education/"),
   (P $IMM $null "Diviser par huit la délivrance de titres de séjour" "Avec des quotas de main-d'œuvre qualifiée et un regroupement familial conditionné à des ressources et à des tests d'intégration." "$ne/immigration/"),
   (P $IMM "AME" "Remplacer l'Aide médicale d'État par une aide d'urgence" "Économie annoncée de 700 millions d'euros." "$ne/immigration/"),
   (P $SAN "Formation" "Doubler le nombre d'étudiants en médecine d'ici 2030" "Et supprimer Parcoursup, simplifier la LAS/PASS, autoriser l'exercice sous supervision dès la 5e année." "$ne/sante/"),
   (P $SAN "Organisation" "Supprimer les agences régionales de santé" "Transférer leurs responsabilités aux préfets et aux élus ; les maires retrouvent la présidence des conseils d'administration des hôpitaux." "$ne/sante/"),
   (P $SEC "Justice" "Peines planchers pour les récidivistes, fin des réductions de peine automatiques" "Et une sanction systématique, même courte, dès la première infraction." "$ne/securite/"),
   (P $SEC "Mineurs" "Majorité pénale abaissée à 16 ans" "Inversion de l'excuse de minorité dès 13 ans et internats disciplinaires fermés." "$ne/securite/"),
   (P $RET $null "Âge légal de la retraite à 65 ans" "Préalable à une réforme combinant répartition et capitalisation." "$ne/reussir-une-nouvelle-ambition-francaise/"),
   (P $RET "Capitalisation" "Socle par répartition et minimum vieillesse à 1 000 € par mois" "Les autres régimes évoluent vers la capitalisation, à partir des cotisations obligatoires." "$ne/reussir-une-nouvelle-ambition-francaise/"),
   (P $EMP "Contrat de travail" "Contrat de travail unique pour les nouveaux emplois" "Fusion du CDI et du CDD, avec des indemnités de licenciement progressives." "$ne/reussir-une-nouvelle-ambition-francaise/"),
   (P $EMP "Insertion" "Charges patronales négatives pour embaucher des allocataires du RSA" "Pour les personnes au RSA depuis plus de deux ans." "$ne/reussir-une-nouvelle-ambition-francaise/"),
   (P $FIS "Entreprises" "Supprimer la C3S et la CVAE" "Poursuivre la baisse des impôts de production et réformer les droits de succession sur les entreprises." "$ne/reussir-une-nouvelle-ambition-francaise/"),
   (P $DET $null "Une « règle d'or » de limitation des déficits publics" "Inscrite dans les institutions, avec un plan de lutte contre les gaspillages et doublons pendant cinq ans." "$ne/etre-maitre-de-notre-destin/"),
   (P $EUR $null "Négocier un traité de démocratisation de l'Europe" "Et permettre un référendum quand des règles supranationales bloquent l'exercice de la souveraineté." "$ne/etre-maitre-de-notre-destin/")) },

 @{ id="bernard-cazeneuve"; wiki="Bernard Cazeneuve"; party="La Convention"; o="Left"; el=$null; verified=$false
    summary="Ancien Premier ministre (2016-2017). Candidat déclaré depuis le 16 juillet 2026, sans passer par la primaire socialiste, sous le slogan « Tenir la promesse de la France »."; program=$null; proposals=@() },

 @{ id="karim-bouamrane"; wiki="Karim Bouamrane"; party="Parti socialiste"; o="Left"; el=$gPS; verified=$false
    summary="Maire de Saint-Ouen-sur-Seine, vice-président du conseil départemental de la Seine-Saint-Denis. Candidat déclaré depuis le 9 juin 2026, sous le slogan « La France humaine et forte »."; program=$null; proposals=@() },

 @{ id="delphine-batho"; wiki="Delphine Batho"; party="Génération écologie"; o="Left"; el=$null; verified=$false
    summary="Présidente de Génération écologie, députée des Deux-Sèvres, ancienne ministre de l'Écologie. Candidate déclarée depuis le 25 novembre 2025, sous le slogan « L'espérance »."; program=$null; proposals=@() },

 @{ id="selma-labib"; name="Selma Labib"; wiki=$null; party="NPA – Révolutionnaires"; o="FarLeft"; el=$null; verified=$false
    summary="Porte-parole du NPA – Révolutionnaires. Candidature annoncée par son parti le 17 juin 2026."; program=$null; proposals=@() },

 @{ id="florian-philippot"; wiki="Florian Philippot"; party="Les Patriotes"; o="FarRight"; el=$null; verified=$false
    summary="Président des Patriotes, ancien vice-président du Front national. Candidat déclaré depuis le 9 mai 2026 ; il se dit prêt à se retirer au profit d'une candidature souverainiste « plus rassembleuse »."; program=$null; proposals=@() },

 # Mise à jour du 19/11/2026 : candidatures déclarées testées dans les sondages ou portées par un parti établi.
 @{ id="teddy-riner"; wiki="Teddy Riner"; party="Sans étiquette"; o="Other"; el=$null; verified=$false
    summary="Judoka, champion olympique et du monde. Candidat déclaré depuis le 9 novembre 2026, « ni à droite, ni à gauche », sous le slogan « La France qu'on veut ». Programme non publié au 29 novembre 2026 : seules des orientations ont été données dans la presse."; program=$null; proposals=@() },

 @{ id="francois-ruffin"; wiki="François Ruffin"; party="Debout !"; o="Left"; el=$null; verified=$false; st="Withdrawn"
    summary="Député de la Somme, président de Debout !. Candidat déclaré le 1er avril 2025, il a retiré sa candidature le 21 novembre 2026, faute de « grande primaire » de toute la gauche."; program=$null; proposals=@() },

 @{ id="francois-asselineau"; wiki="François Asselineau"; party="Union populaire républicaine"; o="Other"; el=$null; verified=$false
    summary="Président de l'Union populaire républicaine, candidat en 2017 (0,92 %). Candidat déclaré depuis le 31 août 2023, sous le slogan « La France retrouvée »."; program=$null; proposals=@() },

 @{ id="olivier-becht"; wiki="Olivier Becht"; party="Renaissance / Agir"; o="Center"; el=$gMAJ; verified=$false
    summary="Député du Haut-Rhin, ancien ministre délégué au Commerce extérieur. Candidat déclaré depuis le 24 septembre 2026, sous le slogan « Le projet France »."; program=$null; proposals=@() },

 @{ id="gilles-platret"; name="Gilles Platret"; wiki=$null; party="Divers droite"; o="Right"; el=$null; verified=$false
    summary="Maire de Chalon-sur-Saône, ancien vice-président des Républicains. Candidat déclaré depuis le 8 octobre 2026, sous le slogan « Parlons de la France ! »."; program=$null; proposals=@() },

 @{ id="anasse-kazib"; wiki="Anasse Kazib"; party="Révolution permanente"; o="FarLeft"; el=$null; verified=$false
    summary="Cheminot, porte-parole de Révolution permanente. Candidat déclaré depuis le 1er juin 2026, sous le slogan « Faire entendre la voix de notre classe »."; program=$null; proposals=@() },

 @{ id="mira-markovic"; name="Mira Markovic"; wiki=$null; party="Parti animaliste"; o="Other"; el=$null; verified=$false
    summary="Cofondatrice du Parti animaliste. Candidate déclarée depuis le 2 octobre 2026, sous le slogan « Les animaux ont leur candidate »."; program=$null; proposals=@() }
)

$out = foreach ($d in $defs) {
  # Sans article Wikipédia (wiki = $null) : ni photo ni page de crédit.
  # ($null explicite : un $(if) sans branche else serait sérialisé en objet vide.)
  $photo = $null; $credit = $null; $name = $d.wiki
  if ($d.wiki) {
    $t = [uri]::EscapeDataString($d.wiki.Replace(' ', '_'))
    $r = Invoke-RestMethod "https://fr.wikipedia.org/api/rest_v1/page/summary/$t" -UserAgent $ua
    $photo = $r.thumbnail.source -replace '\?.*$', ''; $credit = $r.content_urls.desktop.page
  } else { $name = $d.name }
  [ordered]@{
    id = $d.id; name = $name; party = $d.party; status = $(if ($d.st) { $d.st } else { "Declared" }); orientation = $d.o
    summary = $d.summary; programUrl = $d.program; electorate = $d.el
    photoUrl = $photo; photoCreditUrl = $credit
    verified = $d.verified
    proposals = @($d.proposals)
  }
}
$json = ConvertTo-Json -InputObject @($out) -Depth 6
[System.IO.File]::WriteAllText((Join-Path $PSScriptRoot "..\..\src\Politeia.Web\Data\candidates.json"), $json, (New-Object System.Text.UTF8Encoding($false)))
"ok: $($out.Count) candidats, $(($out | ForEach-Object { $_.proposals.Count } | Measure-Object -Sum).Sum) propositions"
