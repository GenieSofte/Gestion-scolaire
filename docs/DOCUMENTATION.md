# DOCUMENTATION.md

> Document vivant — mis à jour par Claude Code dès que le fonctionnement, l'installation ou l'usage du projet change.
> Créé le 2026-11-04. Mise en route détaillée et pièges connus : `COLLABORATEUR-DEMARRAGE.md`.

## Présentation
GénieSchool est un logiciel de gestion scolaire pour les écoles du Niger. Il fonctionne sans internet sur les postes Windows de l'école (base locale chiffrée) et se synchronise avec un serveur central dès qu'une connexion est disponible. Un dashboard web permet à GénieSoft de gérer les écoles et les licences des postes.

## Installation
Prérequis : SDK .NET 10, Docker, l'outil `dotnet-ef` (`dotnet tool install --global dotnet-ef`).

```bash
git clone https://github.com/GenieSofte/Gestion-scolaire.git
cd Gestion-scolaire

# 1. Postgres de développement (127.0.0.1:5433)
docker compose up -d

# 2. Schéma de la base serveur
dotnet ef database update --project src/GenieSoft.Infrastructure --startup-project src/GenieSoft.Api

# 3. Api (http://localhost:5139, Swagger sur /swagger)
dotnet run --project src/GenieSoft.Api

# 4. Créer la première école (une fois, Api lancée) — la réponse contient etablissementId
curl -X POST http://localhost:5139/api/amorcage/etablissement \
  -H "Content-Type: application/json" \
  -H "X-Cle-Amorcage: cle-amorcage-developpement-uniquement" \
  -d '{"codePays":"NE","nomEtablissement":"École de test","secteur":0,"nomUtilisateurAdmin":"admin","motDePasseAdmin":"MotDePasseSolide123!","nomCompletAdmin":"Administrateur"}'

# 5. Configuration du poste, à côté de l'exécutable compilé :
#    src/GenieSoft.Client/GenieSoft.Client.Desktop/bin/Debug/net10.0/client.settings.json
#    { "ApiBaseUrl": "http://localhost:5139", "EtablissementId": "<etablissementId>" }

# 6. Poste
dotnet run --project src/GenieSoft.Client/GenieSoft.Client.Desktop
```
À la première connexion, le mot de passe d'amorçage doit être changé (il est provisoire, 72 h).
Données de démonstration complètes : `scripts/seed-demo-complet.sh`.
Déploiement de l'Api (Render, `Dockerfile` racine) : chaque déploiement applique les migrations serveur en attente puis lance l'Api ; rien à faire à la main.
Manuel illustré (PDF, captures annotées du vrai logiciel) : texte `installeur/manuel/manuel-utilisateur.md`, repères des captures `src/GenieSoft.Client/GenieSoft.Client.GuideCaptures/Scenarios.cs`. Une fois : `installeur/generer-captures-manuel.sh --preparer --ecole <guid> --utilisateur <nom> --mot-de-passe <mdp>` (poste de démonstration copié de l'Api de dev, rangé dans `~/.cache/geniesoft-poste-demo`) ; puis à chaque version : `installeur/generer-captures-manuel.sh` (captures + PDF `installeur/Manuel-utilisateur-GenieSchool.pdf`). Une capture dont un repère a disparu échoue : mettre à jour `Scenarios.cs` et le texte.
Installation chez une école : installateur Windows `installeur/GenieSchool.iss` (Inno Setup 6), construit par `installeur/construire-installeur.ps1`.

## Structure en bref
- `src/GenieSoft.Domain` : règles métier partagées poste + serveur.
- `src/GenieSoft.Application` : cas d'usage serveur (MediatR).
- `src/GenieSoft.Infrastructure` : Postgres, migrations, sécurité.
- `src/GenieSoft.Api` : API REST et synchronisation.
- `src/GenieSoft.Client/*` : poste Avalonia, base locale, moteur de synchronisation.
- `dashboard-controle/` : dashboard éditeur.
- `tests/` et `*.Tests` : tests. Détail : `STRUCTURE.md`.

## Fonctionnalités disponibles aujourd'hui
- **Connexion** : en ligne ou hors ligne, « Rester connecté » (12 h), verrouillage après 2 h d'inactivité, mot de passe oublié (codes de secours ou support).
- **Tableau de bord** (administration et enseignant), **Statistiques**.
- **Élèves** : liste, fiche, inscription, import CSV, archiver / réactiver, photo, carte scolaire (élève ou classe, avec QR de vérification), certificat de scolarité.
- **Enseignants** : liste, fiche, affectations, emploi du temps, rémunération.
- **Classes**, **Matières**, **Emploi du temps**, **Stages**, **Présences** (appel, justification), **Examens**.
- **Notes & bulletins** : évaluations, saisie, soumission et validation, neutralisation, conseil de classe, bulletins PDF / Word, impression d'une classe.
- **Finances** : assignation des frais, échéanciers, paiements (une, plusieurs ou toutes les échéances), reçus PDF / Word, dépenses, salaires des enseignants.
- **Documents** générés, **Utilisateurs et rôles**, **Journal d'audit**, **Anomalies de synchronisation**.
- **Paramètres** : identité de l'école, académique et règles, frais de scolarité, modèles de bulletin, signature et cachet, compte et sécurité.
- **Dashboard GénieSoft** : création des écoles, licences des postes, suspension, référentiel des pays, récupération assistée d'un administrateur.

## Variables d'environnement requises
Serveur (Api), en production sur Render :
- `ConnectionStrings__PostgreSql` — chaîne de connexion Postgres
- `Jwt__CleSecrete` — clé de signature des jetons (32 caractères minimum)
- `Amorcage__CleSecrete` — clé de création d'une école
- `DashboardAppareils__CleSecrete` — clé des licences de postes
- `DashboardEtablissements__CleSuspension`, `__CleReferentielPays`, `__CleRecuperation` — une clé par action du dashboard (repli : `DashboardEtablissements__CleSecrete`)
- `Relais__Nombre` — nombre de relais devant l'Api (adresse réelle des appelants)

Dashboard : connexion de lecture Postgres (rôle `dashboard_lecture`), `ApiDashboardEtablissements__UrlBase` et les mêmes trois clés (même valeur que côté Api), clés `ApiAmorcage__*` et `ApiDashboardAppareils__*`, `CompteAdmin__*` (compte opérateur, secret TOTP).

Poste : `client.settings.json` (`ApiBaseUrl`, `EtablissementId`).

Aucune valeur réelle dans le dépôt. Une valeur contenant « developpement-uniquement » ou « a-changer-immediatement » empêche le démarrage hors développement.

## Commandes utiles
- `dotnet run --project src/GenieSoft.Api` — lancer l'Api
- `dotnet run --project src/GenieSoft.Client/GenieSoft.Client.Desktop` — lancer le poste
- `dotnet build GenieSoft.slnx` — compiler la solution
- `dotnet test tests/GenieSoft.Application.Tests` — tests (un projet à la fois ; Api : `--filter "FullyQualifiedName~<Classe>"`, Docker requis)
- `dotnet ef database update --project src/GenieSoft.Infrastructure --startup-project src/GenieSoft.Api` — appliquer les migrations serveur
- `dotnet format` — formater le code
- `docker start geniesoft-postgres-dev` — relancer la base de développement si elle s'est arrêtée

## Points d'attention connus
- En déploiement Docker (Render), le conteneur applique les migrations serveur **avant** de lancer l'Api (`docker-entrypoint.sh` exécute le bundle EF `efbundle` produit par le `Dockerfile`, avec `ConnectionStrings__PostgreSql`). Si une migration échoue, l'Api ne démarre pas : lire les journaux du déploiement. Une seule instance : pas de verrou entre instances. Hors Docker (`dotnet run`), l'Api ne migre pas : `dotnet ef database update` à la main.
- Les postes appliquent leurs migrations locales tout seuls au lancement.
- Données du poste : `%LOCALAPPDATA%\GenieSoft\` (Windows), `~/.local/share/GenieSoft/` (Linux). Supprimer ce dossier remet le poste à neuf (saisies non synchronisées perdues). Ne jamais supprimer la clé en gardant la base.
- Un nouveau compte doit faire sa **première connexion avec internet**.
- Hors ligne : 14 jours au plus sans confirmation de licence, puis poste bloqué jusqu'à reconnexion.
- Une évaluation ne compte dans les moyennes et bulletins qu'une fois **Validée**.
- Photos des élèves : fichiers non chiffrés et non synchronisés (à corriger).
- Build du poste qui produit une DLL d'environ 6 Mo ou des erreurs AVLN2000 : toucher `App.axaml`, puis recompiler.
- Tests Api : les lancer classe par classe.

## Mettre à jour la production sans casser la base
Deux bases : la base **serveur** (Postgres sur Render, partagée par toutes les écoles) et la base de **chaque poste** (SQLite chiffré, une par ordinateur). Une migration modifie la structure (colonne, table) ; elle n'efface pas les données, sauf si elle supprime ou renomme.

Ce qui protège déjà le projet :
- **Serveur** : le conteneur applique les migrations (`docker-entrypoint.sh`) **avant** de lancer l'Api ; si une migration échoue, l'Api ne démarre pas. Chaque migration s'applique en entier ou pas du tout.
- **Postes** : chaque poste applique ses migrations locales au lancement, sans rien effacer.

Procédure à chaque mise à jour :
1. **Migrations sans destruction** : ajouter (colonne, table, index), jamais supprimer ni renommer en une fois. Pour retirer ou renommer : (1) ajouter la nouvelle colonne et copier les données, (2) le code utilise la nouvelle, (3) plus tard, supprimer l'ancienne. Ne jamais modifier une migration déjà appliquée en production : en créer une nouvelle.
2. **Sauvegarde juste avant de déployer** : sauvegarde manuelle Render ou `pg_dump`.
3. **Essai sur une copie** : restaurer cette sauvegarde sur la base de dev, appliquer la migration (`dotnet ef database update …`), vérifier.
4. **Serveur d'abord, postes ensuite** : les écoles ne mettent pas tous leurs postes à jour le même jour ; le nouveau serveur doit accepter les anciens postes (d'où la règle 1).
5. **Après le déploiement** : journaux Render (« migrations appliquées » puis « Application started »), puis une connexion et une synchronisation depuis un poste.
6. **En cas de problème** : redéployer la version précédente du code (la colonne ajoutée ne gêne pas l'ancien code) ; restaurer la sauvegarde seulement en dernier recours.

En développement, après chaque `git pull` contenant des migrations du collaborateur : `dotnet ef database update --project src/GenieSoft.Infrastructure --startup-project src/GenieSoft.Api`.

## Ressources liées
- Vision et objectifs → VISION.md
- Choix techniques détaillés → TECH_SPEC.md
- Avancement actuel → PROGRESS.md
- Priorités à venir → ROADMAP.md
- Design → DESIGN.md · Structure → STRUCTURE.md · Conventions → CONVENTIONS.md · Tests → TESTING.md
- Historique complet → `RAPPORT.md` · Sécurité → `AUDIT.md` · Avancement par point → `PLAN/PROGRESSION.md`
