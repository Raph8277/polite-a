# Outils de données

Les fichiers `src/Politeia.Web/Data/*.json` sont la référence éditoriale de Politeïa. Ils sont générés par ces scripts, à lancer depuis Windows PowerShell :

| Script | Produit | Source |
|---|---|---|
| `data/gen-candidates.ps1` | `candidates.json` | Propositions saisies dans le script (une URL officielle par proposition) et photos via l'API Wikipédia |
| `data/gen-polls.ps1` | `polls.json` | Sondages de premier tour saisis depuis les publications des instituts |
| `data/gen-runoffs.ps1` | `runoffs.json` | Sondages de second tour lus sur Wikipédia |

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File tools\data\gen-candidates.ps1
```

## Synchronisation avec Wikipédia (`datasync/`)

`datasync` ajoute à `polls.json` et `runoffs.json` les sondages recensés par Wikipédia qui manquent encore, avec les
parseurs de la veille (mêmes règles de dédoublonnage), et liste les candidatures déclarées absentes de `candidates.json` :

```powershell
dotnet run --project tools/datasync                 # aperçu, ne modifie rien
dotnet run --project tools/datasync -- --write      # fusionne (n'altère jamais un sondage existant)
```

Ajoutez d'abord les nouveaux candidats dans `gen-candidates.ps1` et régénérez `candidates.json` : sinon leurs scores
sont ignorés. Comparez ensuite les nouveaux chiffres avec la publication de l'institut avant de valider.
`gen-polls.ps1` et `gen-runoffs.ps1` réécrivent ces fichiers depuis zéro : ne les relancez pas après une synchronisation.

## Enjeux remplis automatiquement

Dans l'application, la tâche « Remplissage des enjeux » (page /veille) lit chaque jour la page programme officielle
(`programUrl`) et ses sous-pages, et ajoute pour les enjeux encore vides les mesures dont la citation figure mot pour mot
sur la page. Il faut une clé d'API Claude (`Anthropic:ApiKey` ou `ANTHROPIC_API_KEY`). Ces ajouts sont marqués
« Ajoutée automatiquement » ; pour les rendre définitifs, reportez-les dans `gen-candidates.ps1`.

Les scripts doivent rester en **UTF-8 avec BOM**, sinon Windows PowerShell 5.1 corrompt les accents.
L'API Wikipédia limite le nombre de requêtes : évitez d'enchaîner plusieurs exécutions.

## Programmes en PDF

- `pdftext/` extrait le texte d'un PDF, page par page (PdfPig) :
  `dotnet run --project tools/pdftext -- programme.pdf programme.txt`
- `prog2md/` convertit ce texte en Markdown et en liste JSON des mesures. Il est conçu pour la mise en page du programme des Écologistes (2026) :
  `dotnet run --project tools/prog2md -- programme.txt programme.md mesures.json <url du PDF officiel>`
