# Mise en production de GénieSchool — liste de contrôle (Travaux 13 et 14)

À suivre dans l'ordre, case par case. Ne rien cocher sans l'avoir vérifié.

## 1. Avant le jour J

### Secrets et configuration
- [ ] Aucun secret dans git : `git grep -nI "Password=\|SigningKey\|BEGIN PRIVATE"` ne renvoie rien d'autre que des exemples de développement.
- [ ] Sur l'hébergeur, les secrets sont des **variables d'environnement** : `ConnectionStrings__PostgreSql`, clés JWT, `GENIESOFT_SAUVEGARDE_CLE`.
- [ ] `ASPNETCORE_ENVIRONMENT=Production` (le serveur refuse de démarrer avec une clé de développement, AUDIT S1).

### Base PostgreSQL
- [ ] L'API se connecte avec un **rôle PostgreSQL ordinaire** (ni superuser ni `BYPASSRLS`) : un super-utilisateur ignore l'isolement des écoles (RLS, Travail 10).
  Vérifier : `SELECT rolsuper, rolbypassrls FROM pg_roles WHERE rolname = current_user;` → `f | f`.
- [ ] Les migrations ont d'abord été **rejouées sur une copie** de la base de production (restauration de la dernière sauvegarde, puis démarrage de l'API dessus).
- [ ] Après une migration qui crée une table d'école : rejouer `ScriptActivation` (RLS), voir RAPPORT §175.

### Sauvegardes (Travail 13a)
- [ ] `scripts/production/sauvegarde-base.sh` planifié chaque nuit (cron 02:30), journal dans `/var/log/geniesoft-sauvegarde.log`.
- [ ] `GENIESOFT_SAUVEGARDE_DISTANT` renseigné : une copie part **hors du serveur** (rclone).
- [ ] La phrase de chiffrement est rangée **aussi hors du serveur** (sinon une sauvegarde chiffrée est perdue avec lui).
- [ ] `scripts/production/test-restauration.sh` lancé une fois avec succès, puis planifié le 1er de chaque mois.

### Serveur (Travail 13d)
- [ ] `GET /health` répond 200 ; l'hébergeur l'utilise comme sonde (Render : « Health Check Path » = `/health`).
- [ ] Redémarrage automatique activé ; limite de mémoire posée (compose : `mem_limit: 768m`).
- [ ] Alerte quand `/health` passe en « Degraded » (disque plein à 80 %) ou en 503.
- [ ] Journaux d'erreurs gardés 30 jours, sans données personnelles (compose : rotation 5 × 10 Mo).
- [ ] HTTPS avec un vrai certificat ; HSTS actif hors développement.
- [ ] Pare-feu (§245) : seuls 443 (et 22 pour l'administration) sont ouverts. Vérifier **depuis une autre machine** :
      `nmap -Pn -p 1-65535 <adresse du serveur>` → seuls 22 et 443 répondent ; 5432/5433 (PostgreSQL) et 8080 (API brute) restent fermés.
- [ ] SSH par clé seulement : `PasswordAuthentication no` et `PermitRootLogin no` dans `/etc/ssh/sshd_config`.
- [ ] Mises à jour (§245) : correctifs de sécurité du système automatiques (`unattended-upgrades`) ; images reconstruites
      chaque mois (`docker compose pull && docker compose up -d --build`) pour recevoir les correctifs de PostgreSQL et de .NET.

### Postes (Travail 14)
- [ ] Version augmentée dans `GenieSoft.Client.Desktop.csproj` (`<Version>`).
- [ ] Installateur construit avec `construire-installeur.ps1 -Production -CertificatPfx … -AdresseTelechargement https://…` : il est **signé**.
- [ ] L'installateur est déposé à l'adresse HTTPS indiquée.
- [ ] Le contenu de `installeur/sortie/version-poste.json` est recopié dans la configuration du serveur
      (`VersionPoste__Derniere`, `VersionPoste__Minimale`, `VersionPoste__Empreinte`, `VersionPoste__Adresse`, `VersionPoste__Nouveautes`).
- [ ] `VersionPoste__Minimale` n'est montée qu'**après** que les postes ont reçu la nouvelle version : un poste plus ancien
      ne pourra plus envoyer ses données (elles restent gardées sur lui jusqu'à sa mise à jour).
- [ ] Sur un poste de test : une ancienne version installée par-dessus une plus récente est refusée (« Une version plus récente… »).

## 2. Le jour J
1. Sauvegarde manuelle : `sauvegarde-base.sh`, vérifier le message « Sauvegarde du … faite ».
2. Déployer l'API (les migrations s'appliquent au démarrage ; un échec arrête le conteneur, l'ancienne version reste servie).
3. Vérifier `/health`, puis une connexion et une synchronisation depuis un poste de test.
4. Publier l'annonce de version (`VersionPoste__Derniere`) : les postes la verront dans les 6 h ou au prochain démarrage.

## 3. Plan de retour arrière
- **API** : redéployer l'image précédente (Render : « Rollback »). Si une migration a déjà changé le schéma :
  restaurer la sauvegarde du matin (`pg_restore`) dans une base neuve, pointer l'API dessus.
  Les saisies faites entre-temps sur les postes ne sont pas perdues : elles sont dans leur file d'envoi et repartent.
- **Postes** : un poste ne revient jamais à une version plus ancienne (l'installateur le refuse, la base locale a pu changer de format).
  En cas de problème sur un poste, sa base d'avant la mise à jour est dans `%LOCALAPPDATA%\GenieSoft\sauvegardes\avant-migration-*.db`.
- Ce plan a été répété sur la base de test le : ____ (à remplir).

## 4. Poste volé ou perdu (§245)
1. **Désactiver le compte** de chaque utilisateur du poste (ou réinitialiser son mot de passe) : ses jetons sont refusés
   à la requête suivante, le poste ne peut plus ni envoyer ni recevoir. Refuser la licence du poste ne suffit pas : la licence
   n'est contrôlée qu'à l'ouverture du logiciel.
2. Les données restées sur le poste sont chiffrées, mais leur clé suit le **compte Windows** : un compte Windows sans mot de passe,
   ou une session ouverte depuis moins de 12 h (session gardée), les expose. Sur chaque poste : un mot de passe Windows par
   compte et le verrouillage automatique de l'écran.
3. Après réactivation, l'utilisateur choisit un nouveau mot de passe sur un autre poste.
