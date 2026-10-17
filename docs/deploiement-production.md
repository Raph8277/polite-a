# Politikus — Procédure de mise en production

Destinée à la personne qui installe ou met à jour Politikus sur un serveur.
Deux cibles sont décrites : **Linux (systemd + nginx)**, recommandée, et **Windows Server (IIS)**.

---

## 1. Ce qu'il faut savoir avant de commencer

| Point | Conséquence pour l'exploitation |
|---|---|
| Application **Blazor Server** (.NET 10) | Le proxy doit laisser passer les **WebSockets**. |
| **Une seule instance** | Les tâches d'arrière-plan (actualités, veille) et SQLite supposent un seul processus. Pas de répartition de charge ni de « scale-out ». |
| `politikus.db` | Base de référence **effacée et reconstruite à chaque démarrage** depuis `Data/*.json`. Aucune sauvegarde nécessaire, mais le dossier doit être accessible en écriture. |
| `news.db` | Base **persistante** : actualités, éléments de veille, **sondages et propositions validés**, point du jour. **À sauvegarder.** Son schéma est complété automatiquement au démarrage. |
| Chemins des bases | Les chaînes de connexion par défaut sont **relatives** (`Data Source=news.db`). En production, toujours donner un **chemin absolu**, sinon le fichier atterrit dans le dossier courant du service (sous IIS : `C:\Windows\System32\inetsrv`). |
| Accès sortant | Le serveur doit joindre en HTTPS les flux RSS (lemonde.fr, francetvinfo.fr, lefigaro.fr, liberation.fr, 20minutes.fr, lcp.fr), `en.wikipedia.org`, les sites des candidats et, si l'IA est activée, `api.anthropic.com`. |

### Paramètres de production

| Paramètre | Valeur | Obligatoire |
|---|---|---|
| `ASPNETCORE_ENVIRONMENT` | `Production` | oui |
| `ConnectionStrings__Politikus` | `Data Source=<dossier données>/politikus.db` | oui |
| `ConnectionStrings__News` | `Data Source=<dossier données>/news.db` | oui |
| `Watch__AdminKey` | Clé longue et aléatoire (32 caractères ou plus) protégeant `/veille` | oui, sinon `/veille` reste fermée |
| `ANTHROPIC_API_KEY` | Clé `sk-ant-api03-…` | non : sans elle, le point du jour et les suggestions de propositions sont désactivés |
| `ASPNETCORE_FORWARDEDHEADERS_ENABLED` | `true` derrière nginx | oui sous Linux |

Générer une clé d'administration :

```bash
openssl rand -base64 36          # Linux
```
```powershell
[Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(36))   # Windows
```

> Les secrets (`Watch__AdminKey`, `ANTHROPIC_API_KEY`) ne vont **jamais** dans `appsettings.json` ni dans le dépôt :
> uniquement dans l'environnement du service (fichier protégé, voir plus bas).

---

## 2. Construire le paquet (poste de build)

Prérequis : SDK .NET 10.

```powershell
dotnet test Politikus.slnx                                  # doit afficher : échec 0
dotnet publish src/Politikus.Web/Politikus.Web.csproj -c Release -o publish
```

Contrôle du dossier `publish/` (environ 50 Mo) :
- `Politikus.Web.dll`, `wwwroot/`, `web.config` ;
- `Data/candidates.json`, `polls.json`, `issues.json`, `runoffs.json`.

Compressez `publish/` en `politikus-<date>.zip` et conservez l'archive précédente pour un éventuel retour arrière.

---

## 3a. Installation sous Linux (Ubuntu / Debian)

### Prérequis
```bash
sudo apt install -y aspnetcore-runtime-10.0 nginx      # dépôt Microsoft si absent de la distribution
sudo useradd --system --create-home --home-dir /var/lib/politikus politikus
sudo mkdir -p /opt/politikus /var/lib/politikus/data
sudo chown -R politikus:politikus /var/lib/politikus
```
Le dossier personnel `/var/lib/politikus` sert aussi à conserver les clés de protection des données d'ASP.NET Core entre deux redémarrages.

### Déployer les fichiers
```bash
sudo unzip politikus-<date>.zip -d /opt/politikus
sudo chown -R root:root /opt/politikus        # code en lecture seule pour le service
```

### Secrets et paramètres : `/etc/politikus.env` (droits 600)
```ini
ASPNETCORE_ENVIRONMENT=Production
ASPNETCORE_URLS=http://127.0.0.1:5000
ASPNETCORE_FORWARDEDHEADERS_ENABLED=true
ConnectionStrings__Politikus=Data Source=/var/lib/politikus/data/politikus.db
ConnectionStrings__News=Data Source=/var/lib/politikus/data/news.db
Watch__AdminKey=<clé générée>
ANTHROPIC_API_KEY=<facultatif>
```
```bash
sudo chmod 600 /etc/politikus.env && sudo chown root:root /etc/politikus.env
```

### Service : `/etc/systemd/system/politikus.service`
```ini
[Unit]
Description=Politikus (présidentielle 2027)
After=network-online.target

[Service]
User=politikus
WorkingDirectory=/opt/politikus
ExecStart=/usr/bin/dotnet /opt/politikus/Politikus.Web.dll
EnvironmentFile=/etc/politikus.env
Restart=always
RestartSec=10
KillSignal=SIGINT
TimeoutStopSec=30

[Install]
WantedBy=multi-user.target
```
```bash
sudo systemctl daemon-reload && sudo systemctl enable --now politikus
journalctl -u politikus -f        # suivre le démarrage
```

### nginx (HTTPS + WebSockets) : `/etc/nginx/sites-available/politikus`
```nginx
map $http_upgrade $connection_upgrade { default upgrade; '' close; }

server {
    listen 443 ssl http2;
    server_name politikus.example.fr;
    # ssl_certificate / ssl_certificate_key : certificat Let's Encrypt (certbot --nginx)

    location / {
        proxy_pass         http://127.0.0.1:5000;
        proxy_http_version 1.1;
        proxy_set_header   Upgrade $http_upgrade;
        proxy_set_header   Connection $connection_upgrade;
        proxy_set_header   Host $host;
        proxy_set_header   X-Forwarded-For $proxy_add_x_forwarded_for;
        proxy_set_header   X-Forwarded-Proto $scheme;
        proxy_read_timeout 3600s;       # circuits Blazor de longue durée
    }
}
server { listen 80; server_name politikus.example.fr; return 301 https://$host$request_uri; }
```
```bash
sudo ln -s /etc/nginx/sites-available/politikus /etc/nginx/sites-enabled/
sudo nginx -t && sudo systemctl reload nginx
```

---

## 3b. Installation sous Windows Server (IIS)

1. Installer le rôle IIS avec la fonctionnalité **Protocole WebSocket** (Gestionnaire de serveur → Rôles → Serveur Web → Développement d'applications).
2. Installer le **.NET 10 Hosting Bundle**, puis exécuter `iisreset`.
3. Copier `publish/` dans `D:\Sites\Politikus` et créer le dossier de données `D:\PolitikusData`.
4. Créer un pool d'applications `Politikus` : **Aucun code managé**, mode intégré, démarrage **AlwaysRunning**, délai d'inactivité **0**. Sans ces deux réglages, IIS arrête le processus et les tâches d'arrière-plan s'interrompent.
5. Créer le site sur ce pool, avec une liaison HTTPS et un certificat.
6. Donner à `IIS AppPool\Politikus` le droit **Modifier** sur `D:\PolitikusData`.
7. Définir les variables dans `web.config`, section `<aspNetCore>` :
   ```xml
   <environmentVariables>
     <environmentVariable name="ASPNETCORE_ENVIRONMENT" value="Production" />
     <environmentVariable name="ConnectionStrings__Politikus" value="Data Source=D:\PolitikusData\politikus.db" />
     <environmentVariable name="ConnectionStrings__News" value="Data Source=D:\PolitikusData\news.db" />
   </environmentVariables>
   ```
   Placer les **secrets** (`Watch__AdminKey`, `ANTHROPIC_API_KEY`) hors de `web.config` : variables d'environnement système, ou configuration du pool via
   `appcmd set config -section:system.applicationHost/applicationPools /+"[name='Politikus'].environmentVariables.[name='Watch__AdminKey',value='…']" /commit:apphost`.
8. Dans les paramètres avancés du site, activer **Préchargement** pour que les tâches démarrent sans attendre une première visite.

---

## 4. Vérifications après démarrage

| # | Contrôle | Attendu |
|---|---|---|
| 1 | `https://<site>/` | Liste des candidats classés par intention de vote. |
| 2 | Journal de démarrage | Aucune exception ; vers 3 s, ligne « Actualités : N nouvel(s) article(s) » ; vers 10 s, lignes « Veille … ». |
| 3 | `/actualites` | « Mis à jour à l'instant », articles visibles. Le bouton **Actualiser** fonctionne : les WebSockets passent. |
| 4 | `/veille` | Demande la clé d'administration. Une fois ouverte, l'onglet **Tâches** liste 4 tâches avec un dernier passage. |
| 5 | Onglet Tâches, section IA | « API Claude configurée » si une clé a été fournie. |
| 6 | Dossier de données | `politikus.db` et `news.db` présents au **chemin absolu** prévu. |
| 7 | Navigation | Aucune entrée « Veille » dans le menu (normal en Production). |

Échecs connus et sans gravité : les pages programmes du RN et des Écologistes répondent « 403 » aux robots. Elles apparaissent « en erreur » dans l'onglet Tâches.

---

## 5. Sauvegarde

Seul `news.db` est à sauvegarder : il contient les validations faites dans `/veille`.

```bash
# Linux, tous les jours à 3 h (crontab de l'utilisateur politikus)
0 3 * * * sqlite3 /var/lib/politikus/data/news.db ".backup '/var/backups/politikus/news-$(date +\%F).db'"
```
Sous Windows, une tâche planifiée qui exécute `sqlite3.exe ... ".backup ..."` fonctionne de la même façon. Une simple copie du fichier pendant que le service tourne n'est pas fiable.
Conservez 30 jours de sauvegardes.

Pour rendre définitifs les sondages et propositions validés, reportez-les régulièrement dans `Data/*.json` lors d'une mise à jour. L'application ne les duplique pas.

---

## 6. Mise à jour d'une version

1. Construire et tester le nouveau paquet (§ 2).
2. Sauvegarder `news.db` (§ 5).
3. Arrêter : `sudo systemctl stop politikus`, ou arrêter le pool IIS.
4. Remplacer le contenu de `/opt/politikus` (ou `D:\Sites\Politikus`) par le nouveau paquet. Ne **pas** toucher au dossier de données ni à `/etc/politikus.env`. Sous IIS, conserver les ajouts faits au `web.config`.
5. Redémarrer, puis refaire les vérifications du § 4.

Durée d'interruption : moins d'une minute. Les visiteurs connectés voient « Rejoining the server… », puis la page se recharge.

### Retour arrière
Arrêter le service, restaurer l'archive précédente et, si la nouvelle version a mal écrit en base, la sauvegarde de `news.db` du jour, puis redémarrer.

---

## 7. Exploitation courante

| Réglage (`appsettings.json` ou variable `Section__Clé`) | Défaut | Rôle |
|---|---|---|
| `News:IntervalMinutes` | 30 | Fréquence de collecte des actualités |
| `News:RetentionDays` | 60 | Durée de conservation des articles |
| `Watch:PollsIntervalHours` | 6 | Lecture de Wikipédia pour les sondages |
| `Watch:ProgramsIntervalHours` | 24 | Relecture des pages programmes |
| `Watch:BriefHour` | 19 | Heure de Paris du point du jour |
| `Anthropic:Model` | `claude-sonnet-5-5` | Modèle utilisé pour l'IA |
| `News:Enabled`, `Watch:Enabled` | `true` | Couper une fonction sans redéployer (après redémarrage) |

- **Coût de l'IA** : un point du jour par jour, plus des suggestions uniquement quand une page programme change. Fixez une limite de dépense mensuelle dans la console Anthropic.
- **Clé d'administration compromise** : en générer une nouvelle, mettre à jour l'environnement, redémarrer.
- **Journaux** : `journalctl -u politikus` (Linux) ou journal d'événements Windows / `stdoutLogEnabled` d'ASP.NET Core Module (IIS).

---

## 8. Limites actuelles

- **Accès à `/veille`** : une clé partagée, sans comptes ni limitation du nombre d'essais. Suffisant pour un petit nombre d'administrateurs. Pour plus de sécurité, restreindre en plus `/veille` par adresse IP au niveau de nginx ou d'IIS.
- **Pas de point de contrôle d'état** (`/health`) pour une supervision automatique : surveiller la page d'accueil (HTTP 200).
- **Montée en charge** : une seule instance (voir § 1). Si un jour plusieurs serveurs sont nécessaires, il faudra une base partagée (PostgreSQL), un processus de mise à jour séparé et un backplane SignalR.
- **Robot** : le User-Agent `PolitikusBot/1.0` n'indique pas de contact. Wikimedia recommande d'y ajouter une URL ou une adresse de contact du site en production.
