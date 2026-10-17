# Outils de données

Les fichiers `src/Politikus.Web/Data/*.json` sont la référence éditoriale de Politikus. Ils sont générés par ces scripts, à lancer depuis Windows PowerShell :

| Script | Produit | Source |
|---|---|---|
| `data/gen-candidates.ps1` | `candidates.json` | Propositions saisies dans le script (une URL officielle par proposition) et photos via l'API Wikipédia |
| `data/gen-polls.ps1` | `polls.json` | Sondages de premier tour saisis depuis les publications des instituts |
| `data/gen-runoffs.ps1` | `runoffs.json` | Sondages de second tour lus sur Wikipédia |

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File tools\data\gen-candidates.ps1
```

Les scripts doivent rester en **UTF-8 avec BOM**, sinon Windows PowerShell 5.1 corrompt les accents.
L'API Wikipédia limite le nombre de requêtes : évitez d'enchaîner plusieurs exécutions.

## Programmes en PDF

- `pdftext/` extrait le texte d'un PDF, page par page (PdfPig) :
  `dotnet run --project tools/pdftext -- programme.pdf programme.txt`
- `prog2md/` convertit ce texte en Markdown et en liste JSON des mesures. Il est conçu pour la mise en page du programme des Écologistes (2026) :
  `dotnet run --project tools/prog2md -- programme.txt programme.md mesures.json <url du PDF officiel>`
