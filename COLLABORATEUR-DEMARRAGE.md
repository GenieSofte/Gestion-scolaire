# Démarrage — pour le collègue qui rejoint le projet

Ce fichier est un point d'entrée rapide pour savoir où se situer et quoi
prendre en charge sans marcher sur le travail déjà en cours. Il ne remplace
pas la documentation détaillée du projet — il t'y renvoie.

## 1. À lire avant toute chose

`docs/superpowers/plans/2026-09-14-etat-projet-et-prochaines-etapes.md`

C'est LE document de référence de ce projet — état réel du code, ce qui est
fait et vérifié, ce qui reste à faire, et les pièges déjà rencontrés. Lis-le
en entier avant d'écrire la moindre ligne de code : il t'évitera de refaire
des erreurs déjà identifiées (SDK .NET, conventions de test, etc.).

Résumé ultra-rapide de GenieSoft : SIS/ERP scolaire offline-first pour le
Niger. Frontend Avalonia UI et backend Clean Architecture
(Domain/Application/Infrastructure/Api) unifiés sur .NET 10 depuis le
2026-10-01 (RAPPORT.md §38 — avant ça, le backend était sur .NET 8), EF Core
+ PostgreSQL. Le client doit pouvoir fonctionner sans réseau continu — c'est
pour ça qu'il y a un mécanisme de synchronisation entre une base locale
SQLite et le serveur.

## 2. Mise en route locale

Aucun README n'existe encore pour ça — voici les étapes concrètes pour
avoir le projet qui tourne chez toi, dans l'ordre.

**Prérequis** : SDK .NET 10 installé. Tous les projets de la solution
ciblent `net10.0` depuis le 2026-10-01 (RAPPORT.md §38) — plus de mélange
8/10, le SDK 10 seul suffit désormais partout.

1. **PostgreSQL** — `docker compose up -d` à la racine du dépôt (ou
   `docker-compose up -d` selon ta version de Docker). Le
   `docker-compose.yml` du dépôt correspond exactement à la config par
   défaut de `src/GenieSoft.Api/appsettings.Development.json` (port 5433) —
   rien à modifier.
2. **Appliquer les migrations** :
   ```bash
   dotnet ef database update --project src/GenieSoft.Infrastructure --startup-project src/GenieSoft.Api
   ```
   (installe l'outil si besoin : `dotnet tool install --global dotnet-ef`)
3. **Lancer l'Api** : `dotnet run --project src/GenieSoft.Api` — écoute par
   défaut sur `http://localhost:5139` (Swagger sur `/swagger`).
4. **Amorcer le premier établissement** (une seule fois, l'Api doit
   tourner) — la clé de développement est déjà dans
   `appsettings.Development.json` (`Amorcage:CleSecrete`) :
   ```bash
   curl -X POST http://localhost:5139/api/amorcage/etablissement \
     -H "Content-Type: application/json" \
     -H "X-Cle-Amorcage: cle-amorcage-developpement-uniquement" \
     -d '{"codePays":"NE","nomEtablissement":"École de test","secteur":0,"nomUtilisateurAdmin":"admin","motDePasseAdmin":"MotDePasseSolide123!","nomCompletAdmin":"Administrateur"}'
   ```
   (`secteur: 0` = Public, `1` = Privé — voir `GenieSoft.Domain.Enums.Secteur`.)
   La réponse contient `etablissementId` — note-le, il te sert à l'étape
   suivante.
5. **`client.settings.json`** — le client Avalonia le lit au démarrage
   (`ConfigurationClient.cs`) mais ce fichier est volontairement gitignoré
   (il est propre à chaque machine) : personne ne va le créer pour toi, et
   son absence plante la connexion **silencieusement**, sans message
   d'erreur visible — c'est le bug qu'on a mis du temps à comprendre au
   début de cette session. Crée-le à la main, à côté de l'exécutable compilé
   (`src/GenieSoft.Client/GenieSoft.Client.Desktop/bin/Debug/net10.0/client.settings.json`
   — le dossier `bin/` n'existe qu'après un premier build) :
   ```json
   {
     "ApiBaseUrl": "http://localhost:5139",
     "EtablissementId": "<le GUID retourné à l'étape 4>"
   }
   ```
   À recréer si jamais tu supprimes le dossier `bin/` (nettoyage, `dotnet
   clean`, etc.) — rien ne te préviendra s'il manque.
6. **Lancer le client** : `dotnet run --project src/GenieSoft.Client/GenieSoft.Client.Desktop`.
   Connecte-toi avec `admin` / `MotDePasseSolide123!` (ou les identifiants
   que tu as choisis à l'étape 4).

## 3. Ce qui est EN COURS — ne pas y toucher sans se coordonner

**Règle simple : si tu ne touches jamais aux dossiers listés ci-dessous, on
ne peut pas se marcher dessus.** Je (Sidikou, avec Claude) travaille
exclusivement sur les couches données/moteur de synchro, jamais sur l'UI.

**EXCEPTION PONCTUELLE (2026-11-06, demandée par Sidikou) — ✅ fait (voir journal) — conduite automatique sur le bulletin :**
`ReglesAcademiquesView`/`ReglesAcademiquesViewModel` (coefficient de la conduite dans la carte « Conduite »), `ConstructeurDocumentBulletin`,
`DocumentBulletin` (`TableauDocumentBulletin.Conduite`), `DocumentBulletinView`, `DocumentBulletinProView`, `GenerateurWordBulletins`,
`GenerateurWordBulletinsProfessionnel` (ligne grisée « CONDUITE » juste au-dessus de « TOTAL ») et leurs tests.

**EXCEPTION PONCTUELLE (2026-11-06, demandée par Sidikou) — ✅ fait (voir journal) — note de conduite par défaut :**
`ReglesAcademiquesView`/`ReglesAcademiquesViewModel` (carte « Conduite »), `ConseilClasseView`/`ConseilClasseViewModel`/`LignesConseil`
(note de conduite, motif, absences non justifiées et sanctions), `AidesTestParametres` (faux établissement) et leurs tests, dont
`ParametresAcademiqueVuesTests` (un champ et un badge « Appliqué » de plus) et `ServicesAcademiqueTests` (l'audit des réglages contient la note de conduite). Spec :
`docs/superpowers/specs/2026-11-06-conduite-par-defaut-design.md`.

**EXCEPTION PONCTUELLE (2026-11-03, demandée par Sidikou) — ✅ fait (voir journal) — salaires des enseignants :**
`FinancesView`/`FinancesViewModel` (4e onglet « Salaires »), `EnseignantsFicheView`/`EnseignantsFicheViewModel` (carte
« Rémunération »), `PresentationFicheEnseignant`, `EnregistrerDepenseViewModel` (la catégorie « Salaires des enseignants » n'y est
plus proposée), deux nouvelles modales `DefinirRemunerationView` et `PayerSalaireView` (+ ViewModels) et leurs tests. Spec :
`docs/superpowers/specs/2026-11-03-salaires-enseignants-design.md`.

**EXCEPTION PONCTUELLE (2026-11-02, demandée par Sidikou) — ✅ fait (voir journal) — n° de carte d'identité et années d'expérience de l'enseignant :**
`EnseignantsNouveauView`, `ModifierEnseignantView`, `EnseignantsFicheView`, leurs ViewModels (`EnseignantsNouveauViewModel`,
`ModifierEnseignantViewModel`, `EnseignantsFicheViewModel`, `PresentationFicheEnseignant`), `ServiceEnseignants*`,
`ServiceFicheEnseignantLocal`, `ModelesFicheEnseignant` et leurs tests. Deux champs facultatifs ajoutés, rien d'autre ne bouge.
Le numéro de carte d'identité n'est visible que des comptes qui peuvent créer ou modifier un enseignant. **Ensuite (lot suivant,
spec d'abord) :** salaires des enseignants dans Finances > Dépenses — fait le 2026-11-03, exception ci-dessus.

**EXCEPTION PONCTUELLE (2026-10-28, demandée par Sidikou) — boutons masqués sans le droit — ✅ fait (voir journal) :**
`ElevesListeView`, `TableauDeBordView`, `EnseignantsListeView`, `FinancesView`, `PresencesView`, `ClassesFicheView` et leurs
ViewModels (+ tests) : une propriété `PeutX` par droit, sur le modèle de `ElevesFicheViewModel.PeutEnregistrerPaiement`, liée par
`IsVisible`. Aucune mise en page modifiée. Nouvel élève / Importer (`eleve.creer`), Importer des photos (`eleve.creer` ou
`eleve.modifier`), Nouvel enseignant (`enseignant.creer`), Enregistrer un paiement (`paiement.creer`), appel (`presence.creer`).
Ajoutés en cours de route, même défaut : Inscrire un élève (`inscription.creer`), et dans Finances Assigner des frais
(`echeancier.creer`), Enregistrer une dépense (`depense.creer`), Annuler une dépense (`depense.annuler`). Sur Présences, sans le
droit, le bouton est remplacé par un bandeau « Consultation seule ». **Règle pour toi :** un nouveau bouton d'écriture reçoit sa
propriété `PeutX` (même droit que le service local).

**EXCEPTION PONCTUELLE (2026-10-28, collègue prévenu) — synchronisation fermée par défaut — ✅ fait (`1fac2b4`, `4997dda`, `2a64aae`, `fd16acb`) :**
`DroitsPoussee.cs` (nouveau, à côté de `PousserChangementsHandler`), `ServiceElevesLocal`, `ServiceEnseignantsLocal`, `ServicePresencesLocal`,
`ServicePaiementsLocal`, `CodesPermission`, et deux de tes tests (`ServiceMatriculesLocalTests`, `ServiceInscriptionsLocalCapaciteTests` :
leur session reçoit `eleve.creer`, rien d'autre ne change). **Règle désormais :** une table synchronisée sans décision écrite dans
`DroitsPoussee` est refusée à la poussée, et `DroitsPousseeTests.Chaque_table_synchronisee_a_une_decision_ecrite` échoue. **Si tu
ajoutes une table, ou un nouveau chemin du poste qui en crée ou en modifie une, écris sa décision** (droit de la route du serveur
pour la même action). Les boutons concernés sont désormais masqués sans le droit (exception « boutons masqués » ci-dessus).

**EXCEPTION PONCTUELLE (2026-10-30, demandée par Sidikou) — boutons masqués, suite — ✅ fait (`fef9134`) :** `ClassesFicheView`,
`EmploiDuTempsView`, `MatieresFicheView`, `MatieresListeView`, `StagesListeView`, `DocumentsView`, `ExamensView`, `NotesView`
(bouton de génération seulement), `ModelesBulletinView`, `UtilisateursFicheView`, `UtilisateursListeView`, leurs ViewModels
(`UtilisateurLigne`, `SessionExamenPanneauViewModel` compris) et leurs tests. Aucune mise en page modifiée. **Même règle que
ci-dessus :** un bouton d'écriture reçoit sa propriété `PeutX`, et une propriété `PeutX` qui ne regarde que l'état de l'écran
(étape, sélection) doit aussi tester le droit.

**EXCEPTION PONCTUELLE (2026-10-30, demandée par Sidikou) — menus d'export qui ne faisaient rien — ✅ fait :** `DocumentsView.axaml.cs`
(menu du certificat de scolarité) et `NotesView.axaml.cs` (export des bulletins d'une classe), code-behind seulement. **Règle :** dans un
gestionnaire de clic d'un menu déroulant, lire la ligne (`DataContext` du bouton) **avant** `EnregistrementExportBulletins.FermerMenu` :
un menu refermé n'hérite plus du contexte de la ligne.

**EXCEPTION PONCTUELLE (2026-10-31, demandée par Sidikou) — messages de serveur injoignable — ✅ fait :** textes seulement, dans
`MotifBlocageLicence`, `ServiceAuthentification` et `AppShell`. **Règle :** ne pas accuser le réseau du poste quand le serveur n'a
simplement pas pu être joint ; l'application ne sait pas lequel des deux est en cause.

**EXCEPTION PONCTUELLE (2026-10-31, demandée par Sidikou) — Y11 et verrouillage après inactivité — ✅ fait :** `AppShell` (texte du compteur
d'envoi), `MainView`, `MainViewModel`, nouvel écran `VerrouillageView`. **Règles :** une saisie ne part qu'avec le jeton de son auteur ; après
15 minutes sans geste, la session se verrouille par-dessus le travail en cours et « Rester connecté » est retiré jusqu'au déverrouillage.

**EXCEPTION PONCTUELLE (2026-10-31, demandée par Sidikou) — sortie des écrans de blocage et tarif par période — ✅ fait :**
`AppareilBloqueView`, `EtablissementSuspenduView`, leurs ViewModels, `MainViewModel` (bouton « Retour à la connexion ») ;
`AssignerFraisView` et `AssignerFraisViewModel` (bandeau `AvertissementTarif`). **Règle :** un montant pré-rempli par une suggestion se
retire quand la suggestion ne s'applique plus ; une saisie manuelle n'est jamais touchée.

**EXCEPTION PONCTUELLE (2026-10-30, collègue prévenu) — relecture du lot Enseignant — ✅ fait (`e428fa5`) :**
`PousserChangementsHandler` (que tu venais de modifier) : contrôle du cycle de vie des évaluations, des notes d'une évaluation
verrouillée, et ton `VerifierPerimetreEnseignantAsync` étendu aux appréciations, à l'historique des présences et au journal des
notes. Rien d'autre de ton lot n'est touché. **Règle :** une table qu'un enseignant peut écrire passe par ce contrôle de périmètre.

**EXCEPTION PONCTUELLE (2026-10-28, collègue prévenu) — synchronisation fermée aux rôles, lignes système et paiements — ✅ fait (voir journal) :**
`PousserChangementsHandler.cs` (et ses tests) : tables `role`, `rolepermission`, `permission` refusées à la poussée ; modification
d'une ligne système (sans établissement) refusée ; `paiement`, `recu`, `synthesefinanciereeleve` créés seulement avec `paiement.creer`,
paiement et reçu jamais modifiés depuis un poste. Étape suivante prévue : table absente de la liste = refusée (plan écrit d'abord).

**EXCEPTION PONCTUELLE (2026-10-28, collègue prévenu) — droits revérifiés à la poussée — ✅ fait (voir journal) :**
`PousserChangementsHandler.cs` (et ses tests) : une présence poussée dont la justification change exige `presence.justifier` ;
une modification de l'établissement exige `etablissement.modifier` ou `etablissement.signature_gerer`. Le délai (hors délai)
reste contrôlé sur le poste seulement. **Si tu ajoutes une modification de l'établissement côté poste, garde-la par l'un de ces
deux droits**, sinon la poussée la refusera.

**EXCEPTION PONCTUELLE (2026-10-28, autorisée explicitement par Sidikou, collègue prévenu) — installateur et guide d'utilisation — ✅ fait (`4413bac`, `92834ce`), installateur à essayer sous Windows :**
installateur Windows (`installeur/`, Inno Setup) et guide d'utilisation, un seul texte (`Aide/guide-utilisation.md`, ressource du
programme) affiché dans une fenêtre « Guide d'utilisation » et converti en PDF livré par l'installateur. **Fichiers UI touchés** :
nouvelle fenêtre `Views/Modals/GuideUtilisation*` (+ ViewModel), **une ligne « Guide d'utilisation » ajoutée au menu de l'utilisateur
de `Controls/AppShell` (bas de la barre latérale, sous « Mon profil ») et sa commande** (rien d'autre n'y change) et un lien « Guide d'utilisation » sur l'écran de connexion. Si tu as une branche
ouverte sur `AppShell` ou `ConnexionView`, dis-le avant que je fusionne. **Règle pour la suite : quand tu changes le comportement
d'un écran, mets à jour le chapitre correspondant de `Aide/guide-utilisation.md`.**

**EXCEPTION PONCTUELLE (2026-10-28, autorisée explicitement par Sidikou) — rattachement d'un poste à son école — ✅ terminé (`76a1ece`, `cdc46c3`, `dc1e2f2`) :**
l'école créée dans le tableau de bord reçoit un **code de rattachement** (ex. `K7PM-4XQ2`), affiché sur sa fiche ; au premier
lancement, un poste non rattaché demande ce code au lieu d'exiger un `client.settings.json` écrit à la main. Préparation de
l'installateur : l'établissement et les préférences quittent le dossier du programme pour le dossier de données. **Fichiers UI
touchés** : nouvel écran `Views/Auth/RattachementPosteView.axaml` (+ ViewModel), `ViewModels/MainViewModel.cs` (écran de
démarrage seulement), pages `Etablissement` et `NouvelEtablissement` du tableau de bord. Aussi `Configuration/ConfigurationClient.cs`
et `PreferencesLocales.cs`. Si tu as une branche ouverte sur l'un d'eux, dis-le avant que je fusionne.

**EXCEPTION PONCTUELLE EN COURS (2026-10-19, autorisée explicitement par Sidikou) :**
Phase 2 de l'audit `PLAN/RECOMMANDATIONS.md` (Point 3.2 — généraliser `GardeDroits`
aux services locaux qui n'appliquent aucune permission avant d'écrire en SQLite
hors-ligne). Ça touche directement `src/GenieSoft.Client/GenieSoft.Client/Services/*.cs`
(ta zone habituelle), lot par lot — voir `PLAN/PROGRESSION.md` pour l'avancement
exact et la liste des lots restants. **Si tu dois retoucher un des fichiers listés
ci-dessous, vérifie d'abord `PLAN/PROGRESSION.md`/`git log` pour savoir si ce service
a déjà reçu son garde dans ce lot, et rebase plutôt que de repartir d'une copie plus
ancienne.** **Tous les services locaux listés par l'audit sont traités** (lots 1 à 5, terminés le
2026-10-19) : `ServiceEcheanciersLocal`, `ServiceDepensesLocal`, `ServiceCategoriesDepenseLocal`,
`ServiceModesPaiementLocal`, `ServiceClassesLocal`, `ServiceMatieresLocal`, `ServiceStagesLocal`,
`ServiceCreneauxEdtLocal`, `ServiceCoefficientsMatiereLocal`, `ServiceAffectationsEnseignantsLocal`,
`ServiceDocumentsGeneresLocal`, `ServiceInscriptionsLocal`, `ServiceBulletinsLocal`,
`ServiceSessionsExamenLocal`. Reste le lot 6 (revalidation serveur au push générique,
`PousserChangementsHandler` — zone Application, pas Services/*.cs). **Si tu dois toucher les permissions système** (`PermissionConfiguration.cs`/
`RolePermissionConfiguration.cs`, mes fichiers habituels mais partagés par construction) : n'insère jamais
un `Guid` au milieu du tableau `permissionIds` d'un rôle, toujours à la fin (voir le commit `3811eda`
et son commentaire — sinon tu régénères les Guids de toutes les lignes suivantes).

**EXCEPTION PONCTUELLE EN COURS (2026-10-19, autorisée explicitement par Sidikou) :**
Point 7.5 de l'audit (mécanisme transverse Archiver/Réactiver pour `Classe`,
qui n'en avait aucun jusqu'ici). Backend (Application/Api/permission) déjà
traité par des commits antérieurs à cette UI. Cette dernière étape touche
`src/GenieSoft.Client/GenieSoft.Client/ViewModels/Classes/ClassesListeViewModel.cs`,
`.../ClassesFicheViewModel.cs`, `Views/Classes/ClassesListeView.axaml` et
`.../ClassesFicheView.axaml` — **terminé le 2026-10-19** (commits `3417292`,
`80570ea`), rien à coordonner si tu n'as pas déjà une branche ouverte sur ces
4 fichiers précis.

**EXCEPTION PONCTUELLE EN COURS (2026-10-19, même autorisation, même chantier
sécurité) :** mécanisme transverse Historique/traçabilité (Points 8.2 et 12.4
de l'audit) — brancher `IJournalAuditRepository` sur les handlers Application
de l'emploi du temps et des examens, et `JournalAuditDecisions` sur
`src/GenieSoft.Client/GenieSoft.Client/Services/ServiceCreneauxEdtLocal.cs`
(ta zone habituelle). **Terminé le 2026-10-19** (commits `3b53c5b`, `cf59b82`)
— un seul fichier Services touché (`ServiceCreneauxEdtLocal.cs`), aucun autre
service local.

**EXCEPTION PONCTUELLE EN COURS (2026-10-19, continuation de la même
autorisation "foncez sur tout" donnée pour le chantier d'implémentation de
l'audit — pas un nouveau point sécurité, mais le même principe : rester
transparent plutôt que de supposer) :** Point 10.1 (réactivation d'une
matière). Touche largement ta zone habituelle : `src/GenieSoft.Client/GenieSoft.Client/Services/{IMatiereRepository,ServiceMatieres,ServiceMatieresLocal}.cs`,
`ViewModels/Matieres/*`, `ViewModels/Classes/ClassesNouveauViewModel.cs`,
`ViewModels/Enseignants/EnseignantsNouveauViewModel.cs`,
`ViewModels/Modals/{CreneauEdtViewModel,ModifierClasseViewModel,ModifierEnseignantViewModel}.cs`,
`Views/Matieres/*.axaml`. **Terminé le 2026-10-19** (commits `337e6a1`,
`bac271c`). Si tu avais une branche ouverte sur l'un de ces fichiers précis,
dis-le-moi et on compare avant de pousser quoi que ce soit.

**EXCEPTION PONCTUELLE EN COURS (2026-10-19, même autorisation) :** Point 7.3
(correctif minimal du bug « changer l'enseignant/la matière d'une classe
n'est pas pris en compte »). Touche `src/GenieSoft.Client/GenieSoft.Client/Services/{IAffectationEnseignantRepository,ServiceAffectationsEnseignants,ServiceAffectationsEnseignantsLocal}.cs`,
`ViewModels/Classes/{ClasseCarte,ClassesListeViewModel}.cs`,
`ViewModels/Modals/ModifierClasseViewModel.cs`. **Terminé le 2026-10-19**
(commits `953ebdc`, `5a1575a`) — le correctif de fond (sélection multiple de
matières, Point 7.2) n'est PAS traité, reste un chantier séparé plus large.

**EXCEPTION PONCTUELLE EN COURS (2026-10-19, même autorisation) :** Point 11.2
(bug « justification non enregistrée » du Registre des absences). Touche
`ViewModels/Presences/PresencesViewModel.cs` et `Views/Presences/PresencesView.axaml`.
**Terminé le 2026-10-19** (commit `dae8a57`) — Client uniquement, aucun
changement Application/Api.

**EXCEPTION PONCTUELLE EN COURS (2026-10-19, même autorisation) :** Point 5.3
(retrait du bandeau « élèves archivés récemment », demandé explicitement par
l'utilisateur). Touche `ViewModels/Eleves/{EleveLigne,ElevesListeViewModel}.cs`
et `Views/Eleves/ElevesListeView.axaml`. **Terminé le 2026-10-19**
(commit `6dc7180`) — suppression de code uniquement, aucune migration.

**EXCEPTION PONCTUELLE EN COURS (2026-10-19, même autorisation) :** Point 5.2
(import CSV « énormément d'erreurs partout »). Touche
`ViewModels/Modals/ImporterElevesViewModel.cs` uniquement. **Terminé le
2026-10-19** (commit `3257f86`) — Client uniquement, aucun changement
Application/Api/migration ; tolère désormais le séparateur (';'/','/
tabulation), l'encodage (BOM UTF-8/UTF-16, repli Windows-1252), l'absence
d'en-tête, plusieurs formats de date et d'abréviations de sexe.

**EXCEPTION PONCTUELLE EN COURS (2026-10-19, même autorisation) :** Point 9.1
(réactivation d'un stage archivé — même mécanisme que Point 10.1/Matière).
Touche `ViewModels/Stages/{StageLigne,StagesListeViewModel}.cs` et
`Views/Stages/StagesListeView.axaml`. **Terminé le 2026-10-19**
(commit `3792843`) — Stage n'a pas de fiche dédiée (contrairement à
Matière), seul l'écran Liste était à modifier côté UI.

**EXCEPTION PONCTUELLE EN COURS (2026-10-19, même autorisation) :** Point 6
(modales trop grandes — hauteur bornée à la fenêtre, défilement interne).
Touche `Views/MainView.axaml` (hôte du ModalHost, fichier partagé à fort
trafic — un seul changement ciblé : enveloppe le `ContentControl` de
`ModalActif` dans un `ScrollViewer`, rien d'autre dans ce fichier n'a
changé). **Terminé le 2026-10-19** (commit `3069720`) — aucune modale
individuelle touchée, le correctif est entièrement à l'hôte.

**EXCEPTION PONCTUELLE EN COURS (2026-10-19, même autorisation) :** Points
12.1/12.2/12.3 (Examens : retour en arrière, ajout de classe après création,
détection automatique des inscriptions). Touche
`ViewModels/Examens/SessionExamenPanneauViewModel.cs` et
`Views/Examens/ExamensView.axaml`. **Terminé le 2026-10-19**
(commit `d1a7c5f`) — aucune nouvelle permission seedée (chaque nouvelle
commande réutilise la permission de l'action qu'elle prolonge/annule),
donc aucune migration.

**EXCEPTION PONCTUELLE EN COURS (2026-10-19, même autorisation) :** Point 13.1
(Finance : assignation de frais multi-périodes, paiement groupé). Touche
`ViewModels/Modals/AssignerFraisViewModel.cs` et
`Views/Modals/AssignerFraisView.axaml`. **Terminé le 2026-10-19**
(commit `c2b2f3c`) — aucune nouvelle permission seedée, donc aucune
migration. La refonte UI de "Enregistrer un paiement" (sélection multiple
d'échéanciers) n'a volontairement pas été faite cette session (voir
PLAN/PROGRESSION.md) — seule la capacité backend/service est livrée ;
aucun fichier UI de cette modale n'a été touché.

**EXCEPTION PONCTUELLE EN COURS (2026-10-19, même autorisation) :** Point 13.2
(Finance : traçabilité des assignations). Touche
`ViewModels/Finances/FinancesViewModel.cs` et
`Views/Finances/FinancesView.axaml` (nouvel onglet "Assignations").
**Terminé le 2026-10-19** (commit `bd2d43d`) — aucune nouvelle permission
seedée, donc aucune migration. Périmètre simplifié par rapport à l'audit
(voir PLAN/PROGRESSION.md) : le sous-rapport "roster par assignation" n'est
pas un mode d'affichage dédié, et l'indicateur "oublis probables" reste hors
périmètre.

**EXCEPTION PONCTUELLE EN COURS (2026-10-20, même autorisation) :** Point 2
(Notes & Bulletins), lot 1 — rendu de bulletin piloté par gabarit. Touche
`ViewModels/Documents/BulletinViewModel.cs` et
`Views/Documents/BulletinView.axaml`. **Terminé le 2026-10-20**
(commit `8aad66a`) — nouvelle colonne `Bulletin.GabaritBulletinId` (nullable,
migration en 2 parties, voir ci-dessous) et 2 gabarits système seedés,
aucune nouvelle permission. Lot 1 seulement (sur 4 au total pour ce point,
"le plus gros chantier" de l'audit) — reste PDF/DOCX/signatures/impression,
sélection/annulation de notes tracée, mode de moyenne finale ; voir
PLAN/PROGRESSION.md pour le détail des lots restants.

**Migration en 2 parties, pas une seule** (`AjoutGabaritBulletinIdEtGabaritsSystemeBulletin`
puis `AjoutGabaritBulletinIdFk`) — recommandation d'EF Core lui-même : ajouter
une FOREIGN KEY à une table SQLite existante force un rebuild de table, qui a
besoin de désactiver PRAGMA foreign_keys (opération non transactionnelle), ce
qu'EF Core refuse de mélanger avec un InsertData (transactionnel) dans UNE même
migration. Si tu ajoutes toi-même une FK à une table existante côté SQLite
(Client.Data), scinde en 2 migrations dès le départ plutôt que de découvrir
l'avertissement après coup.

**EXCEPTION PONCTUELLE EN COURS (2026-10-20, même autorisation) :** Point 7.1
(fiche classe) — carte "Présence aujourd'hui" (vrai décompte du jour, plus de
"8/10" en dur) et "Faire l'appel" câblé vers l'écran Présences réel. Touche
`ViewModels/Classes/ClassesFicheViewModel.cs` et
`Views/Classes/ClassesFicheView.axaml`. **Terminé le 2026-10-20**
(commit `f3080e4`) — aucune nouvelle permission/migration. Partiel : le
résumé "Emploi du temps" de cette même fiche reste démonstratif (bloqué sur
le Point 8, pas encore traité) ; voir PLAN/PROGRESSION.md.

**EXCEPTION PONCTUELLE EN COURS (2026-10-24, chantier « mot de passe oublié », lot 1 — durcissement) :**
correctifs de sécurité de la connexion et des mots de passe, validés par Sidikou (pas de 2FA pour les
administrateurs d'établissement ; la 2FA ira sur le tableau de bord GénieSoft, lot 3). Déjà fait :
le gabarit commun des champs (`Resources/Controls/Champs.axaml`) transmet enfin `PasswordChar` au
présentateur — **tous les mots de passe de l'application s'affichaient en clair** (commit `1f8a933`) ;
connexion à réponse unique + limite par IP (`a5d2ed2`) ; tampon de sécurité dans le jeton (sessions
coupées après changement/réinitialisation de mot de passe, désactivation, changement de rôle) et
expiration à 72 h du mot de passe temporaire — **migration `AjoutTamponSecuriteEtExpirationMotDePasseTemporaire`
(serveur + poste)**, colonnes `tampon_securite`/`mot_de_passe_temporaire_expire_le` sur `utilisateur`,
et l'Étape 16 de `MigrationsLocales` retire ces deux colonnes à la création d'une très vieille table
(même procédé que ton `gabarit_bulletin`). `POST /api/utilisateurs/moi/mot-de-passe` renvoie désormais
200 + un nouveau jeton (plus 204) : `ServiceUtilisateurs.ChangerMonMotDePasseAsync` le reprend tout seul.
**Reste, dans ta zone :** la réinitialisation par un administrateur exigera son propre mot de passe —
touche `ViewModels/Utilisateurs/{UtilisateursListeViewModel,UtilisateursFicheViewModel}.cs` et une petite
modale de confirmation. Dis-moi vite si tu as une branche ouverte sur ces fichiers.
**Lot 4 (2026-10-25, commit `e33302c`)** : récupération assistée par le support GénieSoft. Dans ta zone, seulement
`PremiereConnexionView.axaml` (un bandeau `warn` de plus, lié à `AvertissementSupport`) et un libellé dans
`LibellesAudit.cs`. **Nouvelle colonne `reinitialise_par_support_le` sur `utilisateur` (serveur + poste)**, également
retirée par l'Étape 16 de `MigrationsLocales` : si tu ajoutes une migration locale, rebase d'abord (25 migrations attendues).

**EXCEPTION PONCTUELLE (2026-10-25, conditions d'utilisation, commit `2ccacf9`, demandée par Sidikou) :** nouveaux écrans
`Views/Auth/ConditionsUtilisationView` (après la connexion) et `Views/Modals/DocumentLegalView`, contrôle `Controls/DocumentJuridique`.
**Ta zone, touchée** : `ConnexionView.axaml` (liens « Conditions d'utilisation · Confidentialité » sous le formulaire),
`ParametresSecuriteView.axaml` (ligne « Documents légaux » dans la carte du compte), `MainViewModel.cs` (écran « Conditions
d'utilisation » entre la connexion et le tableau de bord) et **`Resources/Controls/Selection.axaml`** : le gabarit de CheckBox et de
RadioButton utilise maintenant une grille `Auto,*` au lieu d'un `StackPanel` horizontal, parce qu'un libellé long ne passait jamais à la
ligne. Un libellé court s'affiche comme avant ; si tu vois une case dont l'alignement a changé, dis-le-moi.

**EXCEPTION PONCTUELLE (2026-09-30, autorisée explicitement par Sidikou) :
j'ai aussi corrigé des bugs UI sur le domaine Élèves**, trouvés en testant
l'appli à la main écran par écran, 9 points au total numérotés #1 à #9.
Branche `worktree-bugs-eleves-1-a-6`. Statut par point :

- **#1 (Fiche Élève : adresse "Quartier Boukoki" figée)** et **#7 (Situation
  financière/Historique de scolarité figés)** : PAS corrigés — ce n'est pas
  un oubli, c'est documenté de longue date dans le commentaire de tête
  d'`ElevesFicheViewModel.cs` ("Eleve ne porte aucun de ces champs côté
  backend"). Sidikou a choisi de laisser tel quel pour l'instant plutôt que
  d'ouvrir un vrai chantier (ajout de champs à `Eleve`, migration, sync).
  "Tuteur absent" (reste de #1) fonctionne déjà correctement (vrai état vide
  relié aux vraies données).
- **#2 (Fiche Classe : niveau "3ème" figé, affichait le mauvais niveau)** :
  corrigé (commit `c51e175`). `ClasseCarte` gagne `NiveauClasseId`,
  `ClassesFicheViewModel` résout le vrai niveau/année via
  `INiveauClasseRepository`/`IAnneeScolaireRepository`.
- **#3 (grille EDT partant de 7h au lieu de 8h)** : corrigé (commit
  `176e6b1`), plancher `heureMin` était figé à 7h, jamais resserré.
  **Seconde moitié non résolue** : "la matière n'est visible que sur la
  dernière heure d'un créneau de plusieurs heures d'affilée" (confirmé par
  Sidikou : un seul créneau, pas plusieurs créneaux consécutifs). Vérifié en
  lecture de code (calcul de Height, alignement du StackPanel dans le bloc,
  ordre des calques Reperes/blocs) sans trouver de cause certaine — aucun
  outil GUI disponible dans ce sandbox pour vérifier le rendu réel. À
  reproduire avec toi ou le collègue devant l'écran.
- **#4 (crash à l'ouverture du journal d'audit)** : PAS corrigé, mis de côté
  sur décision de Sidikou. Ce n'est PAS un bug de notre code : la trace
  complète est entièrement interne à Avalonia (aucune ligne du projet) —
  voir le journal ci-dessous pour la trace complète et l'analyse.
- **#5 (bouton "Inscrire un élève" caché dans le menu "…")** : corrigé
  (commit `7919cc2`), sorti en bouton visible à côté de "Nouvel élève".
- **#6 (élève inscriptible plusieurs fois)** : corrigé (commit `4082c8f`),
  `CreerInscriptionHandler`/`ServiceInscriptionsLocal` vérifient maintenant
  qu'aucune inscription n'existe déjà pour ce couple (élève, année scolaire).
- **#8 (barre de recherche Élèves) et #9 (impossible de désactiver un
  élève)** : hors du périmètre choisi par Sidikou pour ce lot (il a dit
  "1 à 6"), pas traités à l'époque. #9 **mis à jour (2026-10-01, RAPPORT.md
  §39.2)** : l'hypothèse ci-dessus ("il suffit de créer un statut INACTIF")
  était incomplète — il y avait un vrai bug derrière, trouvé en lecture de
  code pendant un lot séparé (Interface Nouvel Élève) : `Eleve.ChangerStatut()`
  ne mettait jamais à jour `Eleve.Actif`, quel que soit le statut choisi.
  Corrigé à la racine par un nouveau `StatutEleve.CompteCommeActif` (bool),
  sur le modèle déjà correct d'`Enseignant.Desactiver()/Activer()`. "Désactiver
  cet élève" fonctionne réellement désormais, à condition que le statut
  choisi ait `CompteCommeActif = false`.

**Nouvelle exception ponctuelle (2026-10-12, autorisée explicitement par
Sidikou sur demande directe, hors de tout lot en cours)** : bug signalé en
testant l'appli — cocher "Professionnel" (ou n'importe laquelle des 4 cases
Cycles/2 cases Types d'enseignement dans Paramètres) ne faisait jamais
réapparaître le module correspondant ("Stages" pour Professionnel), même
après navigation. Cause : `IsChecked="{Binding X}"` en TwoWay (défaut
Avalonia) pose la propriété liée à `true` AVANT que `Command` ne s'exécute —
la garde "si déjà actif, ne rien faire" du ViewModel voit donc un état déjà
"actif" dès le premier clic et retourne sans jamais appeler le repository,
sans aucune erreur visible. Corrigé (commit `6b52a6c`) : les 6 cases passent
en `Mode=OneWay` — `ParametresView.axaml` uniquement, aucune ligne de
ViewModel modifiée (le code existant était déjà correct dans son intention).
Détail complet, y compris la limite de test assumée (aucun test automatisé
existant ne peut exercer un bug qui vit entièrement dans le mode de binding
XAML) dans le message du commit. **Pas vérifié visuellement de mon côté**
(pas d'affichage disponible dans cet environnement) — à confirmer en
cliquant réellement la case sur un poste réel avant de considérer ça clos.

Ça reste une exception ponctuelle : je repasse sur données/synchro
uniquement après ce lot, sauf nouvel accord explicite.

État actuel : l'étape 6 de la feuille de route de synchronisation
offline-first est découpée en 3 sous-projets indépendants. Le sous-projet 1
(journaliser les écritures serveur) est **terminé et fusionné**. Le
**sous-projet 2 (généraliser le registre de synchro) est maintenant
intégralement terminé et fusionné dans `main`** — les 6 lots (structure
scolaire, élèves & vie scolaire, notes & évaluations, finances, bulletins,
emploi du temps / divers) sont clos, 57 entités couvertes au total, 13
hybrides, aucune modification du mécanisme partagé depuis le lot 1.

Je suis maintenant dans le **sous-projet 3 : brancher les ViewModels sur de
vrais repositories locaux**. Spec :
`docs/superpowers/specs/2026-09-19-branchement-viewmodels-repositories-locaux-design.md`.
**Le lot 3a (Fondation) est terminé et fusionné dans `main`.** Il a posé
la mise en cache du JWT après connexion en ligne, le repli sur
l'authentification locale si le serveur est injoignable, la
synchronisation en tâche de fond (démarrage + toutes les 5 min), et câblé
en local le **domaine Élèves — écrans Liste et Nouveau uniquement**
(`ElevesListeViewModel.cs`, `ElevesNouveauViewModel.cs`, plus les
nouveaux `ServiceElevesLocal.cs`/`ServiceStatutsElevesLocal.cs` dans
`GenieSoft.Client/Services/` et `LocalEleveRepository.cs`/
`LocalStatutEleveRepository.cs` dans `GenieSoft.Client.Data/`).

**Point de coordination important, ça change à partir de maintenant** :
ce sous-projet touche directement les `ViewModels` et les `Services` du
client — exactement la zone que la section 4 ci-dessous te proposait
jusqu'ici comme "libre" (câbler d'autres écrans en HTTP direct). **Cette
recommandation est maintenant obsolète** : le chemin HTTP direct est
voué à être remplacé, lot après lot, par ce sous-projet — voir la section 4
révisée ci-dessous pour ce qui reste réellement libre.

**Le lot 3b est maintenant terminé et fusionné dans `main` aussi.** Il a
câblé en local les 7 domaines écran restants déjà en HTTP — Matières,
Utilisateurs, Enseignants, Classes, Inscriptions, Présences, Tableau de
bord (Liste/Nouveau seulement, jamais Fiche) — plus 4 entités de référence
sans écran propre dont ces domaines dépendent (StatutEnseignant,
NiveauClasse, AnneeScolaire, SyntheseFinanciereEleve). Voir section
6undecies du document d'état pour le détail complet.

**Le lot 3c (reconstruction de l'écran Notes) est maintenant terminé et
fusionné dans `main`.** Contrairement aux lots 3a/3b (recâblage d'un
chemin HTTP existant), `NotesViewModel` était 100% figé
(aucune donnée réelle) et a été reconstruit pour de vrai : sélection
Classe/Matière/Période réelle, liste d'évaluations, formulaire de
création, saisie de notes par élève. 4 nouvelles paires repository/
service (Evaluation, Note, TypeEvaluation, PeriodeNotation). **Première
fois que `NotesView.axaml` (une vue, pas juste un ViewModel) est modifiée
dans ce sous-projet.** La revue finale de branche a trouvé 1 Critical +
1 Important + 3 Minor ; les 3 premiers sont corrigés (vague de
correction, re-revue approuvée sans réserve), les 2 derniers (F4/F5)
sciemment parqués comme points de vigilance — pas bloquants pour la
synchro, mais nécessitent leur propre petite décision de conception. Voir
section 6duodecies du document d'état pour le détail complet, en
particulier **une vérification qui reste à faire** : aucun agent n'a pu
tester interactivement l'écran (pas d'outil GUI) — une passe manuelle sur
les 5 étapes du flux Notes (sélection → liste → création d'évaluation →
saisie → enregistrement) est encore à faire avant de considérer cet écran
pleinement vérifié — non bloquante pour la fusion (jugement explicite de
la revue finale) mais à ne pas oublier.

**"Emploi du temps" a été retiré du périmètre de tout le sous-projet 3**
(même défaut que les écrans Fiche — aucun constructeur paramétré,
contenu figé sur un enregistrement unique) avant même que ce lot ne
démarre. Voir la spec corrigée du 2026-09-20.

**Le lot 3d (reconstruction de l'écran Finances) est maintenant terminé et
fusionné dans `main`.** Même ampleur que Notes :
`FinancesViewModel` était 100% figé,
reconstruit pour de vrai — tableau réel des soldes par élève, formulaire
"Enregistrer un paiement" (2 points d'entrée : bouton d'en-tête avec
sélection d'élève, action de menu par ligne avec élève déjà déterminé).
3 nouvelles paires repository/service (ModePaiement, Echeancier,
Paiement — cette dernière avec `ServicePaiementsLocal.CreerPaiementAsync`,
qui reproduit la transaction complète du serveur : échéancier + paiement
+ reçu + synthèse financière). Voir section 6terdecies du document d'état
pour le détail complet, y compris **une vérification qui reste à faire** :
même limite qu'au lot 3c, aucun agent n'a pu tester interactivement le
formulaire de paiement (pas d'outil GUI).

**Fix-wave 1 (issue de la revue finale de branche) appliquée** : 1 Critical
+ 1 Important corrigés. Critical — défaut de machine à états dans le
formulaire de paiement (les deux commandes d'ouverture ne réinitialisaient
jamais les champs d'une session précédente, et le bouton d'en-tête restait
cliquable pendant que le formulaire était déjà ouvert) pouvait faire
soumettre un paiement pour l'élève A contre l'échéancier de l'élève B, sans
aucun signal visuel ; corrigé en réinitialisant tous les champs à CHAQUE
ouverture (`ReinitialiserChampsFormulaire`, appelée par
`OuvrirFormulaireGlobal`/`OuvrirFormulairePourEleve`/`FermerFormulaire`) et
en réintroduisant côté client la vérification élève/échéancier de
`CreerPaiementHandler` serveur dans `ServicePaiementsLocal.
CreerPaiementAsync` (défense en profondeur, l'hypothèse du plan qui avait
justifié son omission ne tenait que pour un des deux points d'entrée).
Important — les 3 `StatCard` d'en-tête et l'eyebrow de la page restaient
des données de démonstration figées au-dessus d'un tableau désormais réel ;
corrigé pour les 2 cartes dérivables des données déjà chargées (nombre
d'élèves avec un solde restant, montant total encaissé), la 3e carte
("Reçus émis") retirée plutôt que remplie d'un chiffre fabriqué (aucune
façade `Recu` publique dans ce lot). Toujours en attente : la vérification
interactive du formulaire mentionnée ci-dessus, et les points Minor
sciemment parqués pour un futur lot (test automatisé de
`CreerPaiementAsync`, no-op de formatage FCFA, pagination/compte de
résultats en dur, absence d'état vide).

Groupes candidats passés en revue pour ce lot, décision documentée en
section 6terdecies : Documents (4 fiches) et Portails écartés (même
défaut Fiche) ; `EtatsViewModel`/`TableauDeBordEnseignantViewModel` sont
des coquilles vides, rien à câbler.

**Lot 3e (écran Statistiques) : terminé et fusionné dans `main` (2026-09-21)
— après accord du collègue, transmis par Sidikou.** Je l'avais démarré sans
te prévenir alors que cette section demande de se coordonner d'abord — c'est
un oubli de ma part, relevé par Sidikou pendant l'exécution ; le lot est
resté dans un worktree local, non fusionné, jusqu'à ton accord. Fichiers
touchés (à connaître si tu modifies l'un d'eux à l'avenir) :
- `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Statistiques/StatistiquesViewModel.cs` (réécrit) et `Views/Statistiques/StatistiquesView.axaml` (câblage, sous-titre codé en dur remplacé) — **c'est de l'UI**, jamais modifiée depuis le premier commit du projet ;
- `src/GenieSoft.Client/GenieSoft.Client/Services/ServiceEleves.cs` (`EleveApiDto` gagne `DateNaissance`/`Sexe`, en fin de liste de paramètres) et `ServiceElevesLocal.cs` (mapping) ;
- `src/GenieSoft.Client/GenieSoft.Client.Tests/ElevesListeViewFlyoutTests.cs` (une ligne : le test construit un `EleveApiDto`, il fallait 2 arguments de plus pour qu'il compile — ce fichier est lié au ModalHost) ;
- nouveau `src/GenieSoft.Client/GenieSoft.Client.Tests/ViewModels/Statistiques/StatistiquesViewModelTests.cs`.
Si tu as des modifications en cours sur l'un de ces fichiers, dis-le vite :
la fusion a eu lieu en avance rapide, donc c'est à ta prochaine
synchronisation avec `main` que d'éventuels conflits apparaîtraient chez toi.

**Documents — partie données faite, écran à faire par toi (le collègue).**
Sur demande de Sidikou (ne pas toucher au client), seule la couche données
est faite : `LocalDocumentGenereRepository` dans `GenieSoft.Client.Data/`
(miroir de `EfDocumentGenereRepository`, avec tests et preuve de synchro
bout en bout) et le contrôle de longueur de `TypeDocument` (100) dans
l'entité. Le serveur avait déjà tout (entité, CQRS, contrôleur `api/documents-generes`,
synchro). **Reste, dans ta zone** : l'interface `Client.Services`
(`IDocumentGenereRepository` + son DTO), un `ServiceDocumentsGeneresLocal`
sur le modèle des autres `Service*Local`, la réécriture de
`DocumentsViewModel` (7 lignes inventées aujourd'hui) et le câblage de
`DocumentsView.axaml`. Les 4 écrans "fiche" documents (Bulletin,
CarteScolaire, Certificat, Reçu) restent hors périmètre (pas de navigation
avec paramètre).

**Lot "robustesse synchro/base locale/serveur" : terminé, fusionné dans
`main`, migrations appliquées.** Détail complet en section 7 plus bas
(entrée du 2026-09-22/23). Résumé : isolation par élément au push +
quarantaine côté client (un changement défectueux ne bloque plus tout un
appareil) ; versions de schéma SQLite (la base locale sait évoluer au lieu
de rester figée) ; mot de passe (changement par l'utilisateur,
réinitialisation par un administrateur — **écran client déjà construit par
toi dans Paramètres**, le champ s'appelle `MotDePasseActuel` côté Api,
exactement ce que ton écran envoie déjà, rien à changer de ton côté) ;
`JournalAudit` écrit pour la première fois (paiements, reçus, comptes) —
**la lecture que tu as ajoutée derrière `GenieSoft.Application.JournalAudit`
la consomme déjà** ; bornes de longueur/montant sur ~44 entités du domaine.
Deux lots séparés de ton côté (EDT/Stages/Paramètres/lecture d'audit, puis
Documents + navigation Utilisateurs→Fiche) ont été fusionnés avec celui-ci
— voir le détail des résolutions en section 7.

**Lot "résistance au hors-ligne" (EDT/Stages/Paramètres/Examens) : couche
données terminée et fusionnée dans `main`.** Détail complet en section 7
(entrée du 2026-09-23→27). Les repositories et services locaux existent
pour les 4 écrans, testés et prouvés par synchro bout-en-bout ; **le
recâblage des ViewModels reste entièrement dans ta zone** — un changement
d'une ligne par ViewModel (`new ServiceX()` → `new ServiceXLocal()`),
détaillé dans l'entrée de journal. Tant que ce recâblage n'est pas fait,
ces écrans restent HTTP-only en pratique.

**Chantier "chiffrement SQLite local" (SQLCipher) : abandonné de mon côté
(2026-09-29), aucun code fusionné.** Je l'avais démarré (spec approuvée,
plan écrit) quand tu m'as prévenu que tu avais commencé la même chose en
parallèle — arrêté immédiatement, worktree jeté. Tu l'as terminé de ton
côté (`RAPPORT.md` §28), avec une approche différente et plus aboutie que
la mienne (migration en place au lieu d'un renommage, clé protégée via
`Microsoft.AspNetCore.DataProtection.Extensions`). La spec abandonnée
(`docs/superpowers/specs/2026-09-28-chiffrement-sqlite-locale-design.md`)
reste dans `main` comme trace historique seulement — aucune action
attendue de ta part dessus.

**Lot "pagination de `/api/sync/pull`" : terminé et fusionné dans `main`.**
Détail complet en section 7 (entrées du 2026-09-29). Un nouveau poste qui
tire des dizaines de milliers de changements en attente ne le fait plus
en un seul appel HTTP (risque de timeout/mémoire signalé en `RAPPORT.md`
§10.3) : le serveur pagine par 500, `MoteurSynchronisation` boucle côté
client jusqu'à épuisement dans un même cycle de synchro. Touche
`TirerChangementsHandler`, `EfChangementServeurRepository`,
`TirerChangementsReponseDto` (nouveau champ `PlusDeChangements`, additif)
et `MoteurSynchronisation.cs` — **aucun fichier UI, aucune migration**.

**Deux bugs de fond trouvés et corrigés au passage (2026-09-29), sans
lien direct avec la pagination elle-même mais dans les mêmes fichiers** :
(1) `MoteurSynchronisation` pouvait boucler indéfiniment dans un cycle si
le serveur renvoyait un jour `PlusDeChangements = true` sans faire
progresser le curseur — inatteignable avec le serveur actuel, corrigé par
prudence (garde explicite) ; (2) `PousserAsync` triait l'Outbox
uniquement par horodatage, qui peut être identique pour plusieurs
entités créées dans le même `SaveChanges` — un `Paiement` pouvait alors
être poussé avant le `Recu` qu'il référence (rejet FK côté serveur,
flake connu du test Finances). Corrigé en triant aussi par ordre de
dépendance entre tables (`EntitesSynchronisables.ObtenirOrdre`, nouvelle
méthode). En creusant ce même risque, 3 autres paires mal ordonnées dans
`EntitesSynchronisables.Types` ont été corrigées, dont une exploitable
par `AmorcerEtablissementHandler` en offline (`Etablissement` était
déclaré après des dizaines d'entités qui le référencent). **Si tu ajoutes
une entité à `EntitesSynchronisables.Types`, sa position compte
maintenant** : elle doit venir après tout ce qu'elle référence par FK et
avant tout ce qui la référence.

**Autres lots possibles, pas démarrés** : Etats/Tableau de bord Enseignant
(coquilles vides, à concevoir). Tout lot qui touche l'interface t'est
annoncé avant démarrage.

**`ElevesFicheViewModel.cs` (et tous les écrans "Fiche" en général, plus
Emploi du temps depuis le brainstorming du lot 3c) sont hors périmètre
pour l'intégralité du sous-projet 3** — aucune navigation avec passage
de paramètre entre écrans n'existe dans le client actuel (gap
architectural séparé, non traité ici). Tu peux donc les considérer comme
libres si tu veux un jour construire ce mécanisme de navigation toi-même,
mais ce n'est pas dans mon périmètre proche.

Les dossiers ci-dessous restent ceux où j'ai travaillé jusqu'ici (sous-projets 1, 2 et lots 3a/3b) :

- `src/GenieSoft.Domain/` (entités, `EntitesSynchronisables`, `FusionChampsHelper`, `IEntiteHybrideEtablissement`)
- `src/GenieSoft.Application/Synchronisation/`
- `src/GenieSoft.Infrastructure/Persistence/` (`GenieSoftDbContext.cs`, `JournalisationServeurInterceptor.cs`, les migrations)
- `src/GenieSoft.Persistence.Commun/` (configurations EF)
- `src/GenieSoft.Client/GenieSoft.Client.Data/` (moteur de synchro + tous les `Local*Repository.cs`, y compris ceux du lot 3b : Matiere, Utilisateur (déjà existant), StatutEnseignant, NiveauClasse, AnneeScolaire, Enseignant, Classe, Inscription, Presence, SyntheseFinanciereEleve ; ceux du lot 3c : Evaluation, Note, TypeEvaluation, PeriodeNotation ; ceux du lot 3d : ModePaiement, Echeancier, Paiement, Recu ; ceux du lot "résistance au hors-ligne" : CreneauEdt, Stage, Filiere, TypeFiliere, TypeFrais, PeriodeFrais, Appareil, EtablissementCycleActif, EtablissementTypeEnseignementActif, GrilleTarifaire, Etablissement, SessionExamen, CandidatExamen)
- `src/GenieSoft.Client/GenieSoft.Client/Services/*Local.cs` (tous — `ServiceAuthLocale.cs`, `ServiceSynchronisationArrierePlan.cs`, et tous les `Service*Local.cs` posés aux lots 3a/3b/3c/3d), ainsi que `ServiceAuthentification.cs`
- `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Auth/ConnexionViewModel.cs`, `MainViewModel.cs`
- `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Eleves/ElevesListeViewModel.cs`, `ElevesNouveauViewModel.cs`
- `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Matieres/*.cs`, `Utilisateurs/*.cs`, `Enseignants/*.cs`, `Classes/ClassesListeViewModel.cs`, `Classes/ClassesNouveauViewModel.cs`, `Inscriptions/InscriptionsNouveauViewModel.cs`, `Presences/PresencesViewModel.cs`, `TableauDeBordViewModel.cs` (Liste/Nouveau uniquement — pas les "Fiche", toujours hors périmètre)
- `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Notes/NotesViewModel.cs`, `NoteSaisieLigne.cs` (onglet "Saisie des notes" seulement — l'onglet "Bulletins" reste inchangé), `src/GenieSoft.Client/GenieSoft.Client/Views/Notes/NotesView.axaml`
- `src/GenieSoft.Client/GenieSoft.Client/ViewModels/Finances/FinancesViewModel.cs`, `PaiementLigne.cs`, `src/GenieSoft.Client/GenieSoft.Client/Views/Finances/FinancesView.axaml`

**`ServiceAuthLocale.cs` est maintenant branché par défaut en repli**
(depuis le lot 3a) — `ConnexionViewModel` l'utilise automatiquement si le
serveur est injoignable au moment de la connexion. Tu peux le lire, pas
besoin de le modifier.

**Mise à jour 2026-10-17 (sous-projet 1 du masquage d'écrans par rôle,
branche `worktree-masquage-ecrans-non-admin-sous-projet-1`)** : ce lot touche
de l'UI, hors de mon périmètre habituel. Fichier concerné :
`src/GenieSoft.Client/GenieSoft.Client/Controls/AppShell.cs` (sidebar : masquage
de "Finances"/"Utilisateurs" selon les permissions). Les tâches suivantes du
même sous-projet toucheront aussi des écrans Finances/Utilisateurs/Paramètres.
Pas de commande de fusion tant que le collègue n'a pas donné son accord.

**Évite les fichiers/dossiers listés ci-dessus**, ou préviens-moi avant
d'y toucher — le risque de conflit de fusion et de travail en double y est
le plus élevé.

## 4. Ce que tu peux prendre en charge en parallèle, sans collision

### Option devenue obsolète : câbler d'autres écrans en HTTP direct

**Cette section recommandait auparavant de câbler les écrans restants
directement en HTTP (patron "Interface-seam", section 5 du document
d'état). Ce n'est plus une bonne idée depuis le lot 3a** : le sous-projet
3 remplace maintenant le chemin HTTP direct par des repositories locaux,
écran par écran. **Tous les 8 domaines qui parlaient HTTP direct sont
maintenant câblés en local** (Élèves au lot 3a ; Classes, Enseignants,
Matières, Présences, Tableau de bord, Utilisateurs, Inscriptions au lot
3b) — il ne reste plus aucun écran "déjà câblé mais encore en HTTP".
Restent les écrans jamais câblés du tout hors Notes (lot 3c) et Finances
(lot 3d), tous les deux faits, et Emploi du temps/Documents (4 fiches)/
Portails (exclus, même défaut Fiche) — Documents (écran liste seulement),
Statistiques, Parametres, Examens, JournalAudit, Auth restant — prévus
pour les lots 3e et suivants, pas encore démarrés. Câbler l'un de ces
écrans en HTTP direct maintenant créerait du travail en double quasi
immédiat, pas seulement "plus tard" comme avant.

**Si tu veux quand même avancer sur un écran non câblé**, le patron le
plus utile à suivre est maintenant n'importe lequel des `Service*Local.cs`
déjà posés (`src/GenieSoft.Client/GenieSoft.Client/Services/`) — un
`Service*Local` qui implémente la même interface
`Client.Services.I<Entite>Repository` que la version HTTP l'aurait fait,
mais compose un `Local<Entite>Repository` (`GenieSoft.Client.Data/`, qui
implémente `GenieSoft.Domain.Interfaces.I<Entite>Repository`, à créer sur
le patron des `Ef<Entite>Repository.cs` côté serveur) au lieu de faire un
appel HTTP. **Coordonne-toi avec moi avant de démarrer un domaine** — je
prends les lots 3c+ dans l'ordre du plan, donc si tu veux un domaine
précis, dis-le pour qu'on ne fasse pas le même en double.

**Écrans "Fiche" (Élèves, Classes, Enseignants, Matières, Utilisateurs)** :
hors périmètre de tout le sous-projet 3, donc vraiment libres si ça
t'intéresse — mais ils ont un vrai problème de fond à résoudre d'abord
(aucune navigation avec passage de paramètre entre écrans n'existe dans le
client), pas un simple câblage.

Ignore `GalerieTokensViewModel.cs` et `PrimitivesGraphiquesDemoViewModel.cs`
— ce sont des démos internes du design system, pas des écrans métier.

### Cible .NET du backend — TRANCHÉ ET FAIT (2026-10-01)

Ce point, resté en suspens, est maintenant réglé : tout le backend
(Domain/Application/Infrastructure/Persistence.Commun/Api) et
Client.Data/.Tests sont repassés en `net10.0`, EF Core/ASP.NET Core/Npgsql
bumpés en version 10.x — plus de mélange 8/10 dans toute la solution.
Détail complet (fichiers touchés, cassure OpenApi/Swashbuckle 10.x
corrigée, résultats de test) dans RAPPORT.md §38. Décidé et exécuté côté
Claude/utilisateur sans attendre un accord préalable de ta part — voir le
§38 pour vérifier qu'aucune collision réelle n'affecte ton travail en
cours sur l'étape 6 (aucune n'a été trouvée : les 5 projets backend
compilent et leurs suites de tests passent intégralement après migration).

### Stretch goal : étape 7 (écran "Conflits à résoudre")

Nouvel écran, absent du prototype HTML — liste les lignes de la table
`JournalConflit` (déjà présente côté serveur) et permet de les marquer
résolues. Indépendant du moteur de synchro lui-même, mais demande un peu
de conception avant de coder (nouvel endpoint Api si aucun n'existe encore,
maquette de l'écran). À ne prendre que si les deux options précédentes sont
épuisées, ou si tu préfères commencer par une petite spec.

## 5. Conventions du projet — non négociables

- **Nommage français partout dans le code** (classes, méthodes, variables,
  messages) — cohérent avec l'existant.
- **TDD** sur toute logique métier, pas sur la pure transcription visuelle.
- **SDK .NET** : le `dotnet` du PATH peut résoudre vers une version trop
  ancienne pour cibler `net10.0` selon la machine — vérifie avec
  `dotnet --version` avant de lancer un build qui échoue bizarrement.
- **Messages d'erreur** : tout nouveau `catch` générique (pas
  `AppelApiEchoueException`/`DomainException`, déjà humains) doit passer par
  `TraducteurErreurs.VersMessageHumain(exception)`
  (`GenieSoft.Client.Services`) avant d'atteindre l'UI — jamais une exception
  technique brute affichée telle quelle.
- **Squelette superpowers** (`.claude/skills/`) : ce projet utilise le
  framework de skills Claude Code pour tout travail non trivial —
  `brainstorming` avant de concevoir quoi que ce soit de plus qu'un
  correctif isolé, `writing-plans` pour poser un plan avant l'implémentation
  d'une fonctionnalité complète, `subagent-driven-development` ou
  `executing-plans` pour l'exécuter. Si tu utilises Claude Code aussi,
  invoque ces skills plutôt que d'improviser.
- **Aucune régression** : lance la suite de tests concernée avant de
  committer (`dotnet test <projet>` — voir le document d'état pour les
  spécificités par projet, net8.0 vs net10.0 n'utilisent pas le même SDK).

## 6. Git — pour travailler en parallèle sans se marcher dessus

- Travaille sur une branche séparée (ou un worktree — voir
  `.claude/skills/using-git-worktrees/` si tu utilises aussi Claude Code)
  pour ton lot d'écrans, pas directement sur `main`.
- Un commit par écran/fonctionnalité, message clair.
- `git pull`/`git fetch` avant de démarrer une session de travail — je pousse
  régulièrement sur l'étape 6, autant repartir d'une base à jour pour éviter
  les conflits sur les fichiers partagés (`GenieSoftDbContext.cs`,
  `Directory.Packages.props`, etc. — ceux-là, coordonne-toi avec moi avant
  d'y toucher, même en dehors de la liste de la section 2).

## 7. Journal des commits (mis à jour à chaque commit sur mon côté)

Pour que tu puisses suivre l'avancement sans avoir à décortiquer `git log`.
Une entrée par commit ou petit groupe de commits fortement liés, avec la
date/heure réelle du commit. Le plus récent en premier.

- **2026-11-06** — **conduite automatique sur le bulletin** (dans ta zone, voir section 3), commits `12a8b17` à la mise à jour des journaux, et la mise à jour de deux de tes tests (`ParametresAcademiqueVuesTests` : un champ de plus, valeur 1 ; `ServicesAcademiqueTests` : l'audit des réglages contient `CoefficientConduite`). Avec une note de conduite par défaut, plus besoin de matière Conduite : le moteur donne à chaque élève une conduite à part (`ResultatEleveCalcul.Conduite`, hors de `Lignes`), comptée dans le total avec le nouveau réglage « Coefficient de la conduite » (carte « Conduite » des Règles, vide = 1). Une matière Conduite et ses évaluations sont alors écartées ; sans note dans les matières, pas de moyenne. Bulletin : `TableauDocumentBulletin.Conduite` / `AUneConduite`, ligne grisée « CONDUITE » au-dessus de TOTAL dans `DocumentBulletinView`, `DocumentBulletinProView`, `GenerateurWordBulletins` et `GenerateurWordBulletinsProfessionnel` (hauteur estimée comprise). Migrations serveur et poste `CoefficientConduite` (**39 migrations locales attendues**) ; `coefficient_conduite` ajoutée aux colonnes postérieures d'`etablissement` dans `MigrationsLocales`. **Si tu lis la conduite d'un élève dans le résultat du moteur, prends `calcul.Conduite ?? ligne de nature Conduite`.**
- **2026-11-06** — **note de conduite par défaut** (dans ta zone, voir section 3), commits `7fbbb95` à `fadaeac` et la mise à jour de deux de tes tests : Paramètres › Académique › Règles reçoit la carte « Conduite » (note donnée d'office à chaque élève, vide = la conduite se note par des évaluations, comme avant). Quand elle est remplie, le moteur des bulletins donne à la matière Conduite la note du conseil de classe, sinon le défaut, et ignore les évaluations de conduite. Fenêtre du conseil de classe : note de conduite (de 0 au défaut, jamais au-dessus), motif obligatoire pour une baisse, absences non justifiées et sanctions de la période en lecture seule. Le serveur rejoue les bornes à la poussée et ses synthèses officielles lisent les mêmes données que l'aperçu du poste. Migrations serveur et poste `NoteConduiteParDefaut` (**38 migrations locales attendues**) ; `note_conduite_par_defaut` ajoutée aux colonnes postérieures d'`etablissement` dans `MigrationsLocales`. `LigneConseil`, `ServiceApercuBulletin`, `GenererSynthesesPeriodeHandler` et `PousserChangementsHandler` prennent des paramètres facultatifs de plus en fin de constructeur ; `IConseilClasseRepository.CompterSanctionsAsync` a une implémentation par défaut (tes faux n'ont rien à changer).
- **2026-11-04** — **script de démonstration : une classe pour chaque niveau qui n'en a pas** (`scripts/seed-demo/epp-aigle.sh`) : avant, une seule classe déjà créée suffisait pour que le script n'en crée aucune autre, et les 50 élèves y étaient tous inscrits.
- **2026-11-03** — **script de démonstration pour une école déjà paramétrée** (`scripts/seed-demo-epp-aigle.sh` + `scripts/seed-demo/epp-aigle.sh`, hors de ta zone) : ~50 élèves, formateurs, notes et bulletins de la période en cours, frais avec réductions, paiements et impayés, sessions d'examen. Il lit le paramétrage de l'école sans jamais le modifier ; `seed-demo-complet.sh` reste tel quel pour les tests complets. Aucun changement de code applicatif.
- **2026-11-03** — **salaires des enseignants** (dans ta zone, voir section 3), commits `7ca7373` à `affbc13` : salaire prévu par enseignant (mensuel ou horaire, nouvelle table synchronisée `remunerationenseignant`, dont l'identifiant est celui de l'enseignant) ; un salaire payé est une dépense de la catégorie système « Salaires des enseignants » (identifiant fixe, posée par la migration), avec l'enseignant, le mois et les heures. Fiche enseignant : carte « Rémunération » ; Finances : 4e onglet « Salaires » (mois, prévu, payé, reste, état, « Payer ») et modale « Payer le salaire » ; la catégorie n'est plus proposée dans « Enregistrer une dépense » et son nom ne peut pas être repris par une catégorie personnalisée. Droits : `depense.consulter` pour voir, `depense.creer` pour définir et payer, aucun nouveau code. Migrations serveur et poste `SalairesEnseignants` (**37 migrations locales attendues**). `FinancesViewModel` et `EnseignantsFicheViewModel` prennent deux paramètres facultatifs de plus en fin de constructeur.
- **2026-11-02** — **n° de carte d'identité et années d'expérience de l'enseignant** (dans ta zone, voir section 3) : formulaire « Nouvel enseignant », modale « Modifier », fiche. Migrations serveur et poste `InformationsEnseignant` (36 migrations locales attendues ; si tu en ajoutes une, rebase d'abord). Les écrans bâtissent leur `EnseignantLigne` par `EnseignantLigne.De(...)` : un champ oublié serait effacé par la modale. Au push, sans « enseignant.modifier », seul le statut actif d'un enseignant est appliqué.

- **2026-10-31** — **fusion de tes corrections Z5, Z9, Z11-Z16, W13-W15 (`9075db3`) et libellés du journal d'audit** : conflit réglé sur `ImpressionBulletinsTests` (assertion gardée sur le vrai dossier du profil local). `LibellesAudit` reçoit les 3 actions de connexion ajoutées par Z5, signalées par `PresentationSecuriteTests`. À chaque nouvelle action, pense à ce catalogue.

- **2026-10-31** — **verrouillage après 15 minutes d'inactivité (S-2)** (dans ta zone, voir section 3) : écran `VerrouillageView` posé par `MainView`, mot de passe vérifié hors ligne par `IServiceReverificationMotDePasse`, relancer l'application ne le contourne pas.
- **2026-10-31** — **Y11 : la file d'attente du poste connaît l'auteur de chaque saisie** : nouvelle migration locale `AjoutAuteurChangementSortant`, filtre dans `MoteurSynchronisation`, compteur du pied de barre latérale. Saisies de A retenues jusqu'à sa reconnexion, décision de Sidikou.

- **2026-10-31** — **fusion de tes corrections d'audit (`f44ebdb`) et test d'impression réaligné** : sans conflit. `ImpressionBulletinsTests` attendait encore le dossier temporaire ; depuis W4 les impressions sont sous le profil local, le test le vérifie désormais. Aucun changement de code applicatif.

- **2026-10-31** — **assignation des frais : plus de tarif d'une autre période ; écrans de blocage avec sortie** (dans ta zone, signalés
  par Sidikou). Une période sans tarif gardait le montant pré-rempli pour Trimestre 1, et plusieurs périodes cochées prenaient le tarif de
  la première. Le tarif est résolu pour chaque période cochée : pré-rempli seulement s'il est le même partout, sinon montant vidé et
  bandeau `AvertissementTarif`. La saisie à la main reste possible (non bloquant). « Poste bloqué » et « Établissement suspendu » ont un
  bouton « Retour à la connexion », qui fait le même nettoyage qu'une déconnexion. Suite client complète verte. Pas regardé dans
  l'application lancée.

- **2026-10-31** — **messages de serveur injoignable** (dans ta zone, signalé par Sidikou sur le premier poste Windows : l'écran disait
  de reconnecter le poste à internet alors que c'était Render qui ne répondait pas). Vérification du poste, connexion et synchronisation
  manuelle disent maintenant que le serveur démarre peut-être. Textes seulement. Pas regardé dans l'application lancée.

- **2026-10-30** — **audit d'avant le pilote, constat S-5 : le tableau de bord lit l'adresse réelle derrière les trois relais de
  Render** (rien dans ta zone). Il gardait le réglage par défaut (un relais) : tous les visiteurs partageaient la limite de 10 essais
  de connexion par minute, et n'importe qui pouvait bloquer le support. Nouveau réglage `Relais:Nombre` comme sur l'Api : 3 dans
  `appsettings.json` du tableau de bord, 0 en développement. Un échec de connexion journalise l'adresse retenue, pour vérifier sur
  Render qu'elle est bien celle du poste. `RelaisLimitationConnexionTests` (2 tests). Pas de verrouillage du compte ajouté : il
  rouvrirait le blocage à volonté du support ; la limite par adresse et la double authentification suffisent.
- **2026-10-30** — **audit de sécurité d'avant le pilote, constat S-1 : la synchro n'accepte plus de liens vers une autre école**
  (serveur seulement, rien dans ta zone). La ligne poussée était bien rangée dans l'école du jeton, mais ses liens arrivaient tels quels
  du poste : l'école A pouvait inscrire l'élève et la classe de l'école B, ou donner à son élève le statut de B. Nouveau contrôle
  `IControleReferencesEtablissement` (Domain) / `ControleReferencesEtablissementEf` (Persistence.Commun, câblé côté serveur seulement) :
  chaque clé étrangère du schéma, plus une courte liste de liens non déclarés (`LiensSansCle` : reçu → paiement, modèle de bulletin,
  motifs d'un historique de présence, auteurs d'annulation/neutralisation/suppression), doit viser une fiche de la même école ou une
  ligne système. Vérifié à la création et après la fusion d'une modification ; réponse « introuvable ». `SyncIsolementEcolesTests`
  (6 tests, deux écoles sur PostgreSQL), dont un garde-fou qui échoue si une nouvelle colonne de lien n'est pas couverte. **Si tu
  ajoutes une colonne qui désigne une fiche sans clé étrangère**, ajoute-la à `LiensSansCle`.
- **2026-10-30** — **le certificat de scolarité se télécharge de nouveau** (dans ta zone, signalé par Sidikou : PDF, Word et
  Imprimer ne faisaient rien, sans message). Le clic refermait le menu puis lisait la ligne sur le bouton cliqué ; refermé, le menu
  n'hérite plus du contexte de la ligne, donc le code s'arrêtait en silence. La ligne est maintenant lue avant la fermeture. Même
  défaut corrigé dans Notes (export des bulletins d'une classe depuis le menu d'une ligne). Les autres menus d'export (bulletin, reçu,
  certificat, cartes, emploi du temps) ne lisent pas la ligne après fermeture : non concernés. Test d'écran headless (vrai menu, vrai
  clic) dans `DocumentsViewModelTests`. Pas regardé dans l'application lancée.
- **2026-10-30** (`fef9134`) — **boutons d'écriture masqués sur dix écrans de plus** (dans ta zone, demandé par Sidikou après
  avoir vu un compte Enseignant ouvrir « Modifier » sur la fiche classe puis se faire refuser l'enregistrement). Inventaire de
  toutes les vues ; manquaient : fiche classe (Modifier, Archiver, Réactiver), emploi du temps (Nouveau créneau, Dupliquer ce jour ;
  sans `creneau_edt.modifier`, un bloc reste affiché mais ne s'ouvre plus — `IsHitTestVisible`), matières fiche et liste (dont
  l'ajout de coefficient), stages, documents (Générer, Supprimer), examens (Créer la session ; chaque étape du panneau exige
  maintenant son droit), Notes (génération des bulletins d'une classe), menu « … » des modèles de bulletin, comptes utilisateurs
  (rôle, mot de passe, désactivation ; nouveau code `CodesPermission.UtilisateurDesactiver`). Un test de visibilité par écran ;
  `ExamensViewModelTests` ouvre désormais ses sessions avec les droits d'examen. Pas regardé dans l'application lancée.
- **2026-10-30** (`e428fa5`) — **relecture de ton lot Enseignant (`d515639`) : trois écritures encore possibles depuis un poste
  trafiqué, corrigées dans `PousserChangementsHandler`** (prévenu par Sidikou). Ton lot est solide (synchro descendante filtrée,
  lien compte–fiche imposé par le serveur, périmètre revérifié au push). Il restait :
  1. **une évaluation validée par l'enseignant lui-même** : le statut passait par la fusion comme un champ ordinaire. Sans
     `evaluation.valider`, une évaluation soumise ou validée ne change plus du tout, ne passe jamais à Validée, et la soumission
     exige `evaluation.soumettre` (mêmes règles que `ServiceEvaluationsLocal` et `ServiceChoixNotesLocal`) ;
  2. **une note sur une évaluation verrouillée ou annulée** : refusée sans `evaluation.valider`, vérifiée avant et après la fusion ;
  3. **une appréciation, un historique de présence ou une entrée du journal des notes hors de ses cours** : ton
     `VerifierPerimetreEnseignantAsync` les couvre maintenant. Une appréciation est rattachée par l'inscription de l'élève l'année
     de la période (`IInscriptionRepository`, nouveau paramètre optionnel du handler).
  Tests : 19 dans `PousserChangementsNotesVerrouilleesTests`, deux de bout en bout dans `SyncControllerDroitsTests` (vraie route).
  807 tests Application verts. **Reste ouvert (non fait)** : la synchro descendante filtre par droit, pas par classe ; un
  enseignant reçoit encore les notes, présences et bulletins de toute l'école (masqués à l'écran, lisibles par l'Api avec son jeton).
- **2026-10-28** — **boutons masqués sans le droit** (fait à la demande de Sidikou, dans ta zone). Une propriété `PeutX` par
  droit, liée par `IsVisible`, sur le modèle de `ElevesFicheViewModel.PeutEnregistrerPaiement` : liste des élèves (Nouvel élève,
  Importer, Importer des photos, Inscrire un élève), tableau de bord (Nouvel élève), liste des enseignants (Nouvel enseignant),
  Finances (paiement, frais, dépense, annulation, en haut et sur chaque ligne), fiche classe (Faire l'appel), Présences (bouton
  remplacé par un bandeau « Consultation seule »). Aucune mise en page changée. Guide : une phrase sur les boutons selon le rôle,
  PDF régénéré. 2907 tests du client verts (5 nouveaux). Le bandeau de Présences n'a pas été regardé dans l'application lancée.
- **2026-10-28** — **Render a trois relais, pas un** : relevé sur le serveur réel avec `GET api/diagnostic/adresse`
  (Cloudflare → répartiteur de Render → relais local du conteneur). `Relais:Nombre` passe à 3 en production ; test reproduisant la
  chaîne réelle. Le diagnostic montre maintenant le réglage lu, l'en-tête brut et l'environnement (administrateur seulement).
- **2026-10-28** (`6c7c431`) — **limite de débit par adresse réelle derrière Render** (étape 4 de l'audit). `Program.cs` lit
  `X-Forwarded-For` derrière `Relais:Nombre` relais de confiance (1 dans `appsettings.Production.json`, 0 par défaut) et ne retient
  que la dernière entrée, celle du relais : une adresse inventée par le visiteur ne contourne rien. Avant, toutes les écoles
  partageaient la même limite de connexion. Nouvelle route `GET api/diagnostic/adresse` (compte connecté) pour vérifier le réglage
  sur Render. **Si l'hébergement change (Cloudflare devant, autre hébergeur, serveur sans relais), `Relais:Nombre` doit changer.**
- **2026-10-28** (`1fac2b4`, `4997dda`, `2a64aae`, `fd16acb`) — **synchronisation fermée par défaut** (plan
  `docs/superpowers/plans/2026-10-28-synchronisation-fermee-par-defaut.md`, exécuté). Les décisions de droits sortent du handler dans
  `DroitsPoussee` ; une table sans décision est refusée. 15 tables qu'aucun poste n'écrit (sanctions, incidents, autorisations,
  alertes, barèmes, motifs, types, synthèses de période, lignes de bulletin, journaux du serveur) refusées ; bulletin, synthèse de
  bulletin et établissement créés par le serveur seul ; élève, enseignant, photo, présence, historiques et journal des notes exigent
  le droit de la route du serveur ; 16 tables seulement créées ne se modifient plus depuis un poste (inscription, tuteur, journal
  d'audit, historiques…). Revérification dans le code : la publication d'un bulletin modifie sa synthèse (`bulletin.publier`).
  Gardes locales ajoutées (élève, enseignant, appel, présence, paiement). Tests : inventaire des 73 tables, codes de droit existants,
  refus par catégorie, deux tests de bout en bout par l'Api (un enseignant ne pousse ni faux paiement ni droit). 779 tests
  Application, 2902 tests du client, 5 tests d'intégration PostgreSQL et 10 tests Api verts. Limite connue : l'auteur d'une entrée
  du journal d'audit poussée reste déclaratif.
- **2026-10-28** — **plan de l'étape 3 de l'audit : synchronisation fermée par défaut**
  (`docs/superpowers/plans/2026-10-28-synchronisation-fermee-par-defaut.md`). Décision écrite pour chacune des 73 tables, imposée par
  un test d'inventaire ; gardes locales ajoutées sur la création d'élève, d'enseignant, de présence et de paiement. Rien d'implémenté.
- **2026-10-28** — **audit de sécurité : la synchronisation ne laisse plus passer rôles, lignes système ni faux paiements**
  (`PousserChangementsHandler`). Tables `role`, `rolepermission`, `permission` refusées (un enseignant pouvait s'attribuer des
  droits) ; modification d'une ligne système (sans établissement, commune à toutes les écoles) refusée — le test qui l'acceptait
  est inversé ; `paiement`, `recu`, `synthesefinanciereeleve` exigent `paiement.creer` (aucun droit n'était exigé : n'importe quel
  compte pouvait marquer des frais payés) ; paiement et reçu ne se modifient plus depuis un poste. 745 tests Application et 4 tests
  d'intégration PostgreSQL verts. **Reste prévu** : une table absente de la liste des droits sera refusée par défaut (38 tables en
  création, 41 en modification aujourd'hui ouvertes à tout compte) — plan écrit d'abord ; lecture de l'adresse réelle derrière Render
  pour la limite de débit.
- **2026-10-28** — **tour de sécurité de ton lot `e404945` : deux droits revérifiés à la poussée** (`PousserChangementsHandler`).
  Une présence dont la justification change exige `presence.justifier` (un poste trafiqué pouvait justifier n'importe quelle
  absence) ; une modification de la table `etablissement` exige `etablissement.modifier` ou `etablissement.signature_gerer`
  (elle n'était revérifiée par aucun droit : n'importe quel compte pouvait lever le blocage des bulletins impayés, changer le délai
  ou la numérotation). 5 tests ajoutés, 4 anciens tests reçoivent `etablissement.modifier` ; 733 tests Application verts. Le reste
  de ton lot est sain (plages de matricules par école du jeton, unicité en base, verrou serveur). Restent assumés : capacité et délai
  contrôlés sur le poste seulement, blocage des bulletins dans l'application seulement.
- **2026-10-28** — **guide d'utilisation mis à jour après ton lot `e404945`** (règles académiques, matricule automatique).
  `Aide/guide-utilisation.md` : nouvelle sous-section « Numéroter les matricules automatiquement » (Paramètres › Académique ›
  Règles), matricule en double refusé, classe complète (« Inscrire quand même » réservé à l'administrateur), justification hors
  délai par la direction, bulletin ni exporté ni imprimé en cas d'impayé ; la capacité globale disparaît de la liste des règles.
  PDF régénéré (17 pages). Rien d'autre touché dans ton lot. Rappel : quand un écran change de comportement, le chapitre du guide
  qui le décrit change avec lui.
- **2026-10-28** (`4413bac`, `92834ce`) — **installateur Windows et guide d'utilisation**. `installeur/` : script Inno Setup
  (`GenieSchool.iss`) et `construire-installeur.ps1` (publication autonome win-x64, `client.settings.json` avec l'Api en https,
  signature facultative, version = `<Version>` du `.csproj` Desktop) — **à compiler sous Windows** (SDK .NET 10 + Inno Setup 6), pas
  encore essayé. Guide : `Aide/guide-utilisation.md` (ressource du programme), fenêtre `GuideUtilisationView` ouverte depuis le menu de
  l'utilisateur d'`AppShell` et l'écran de connexion ; `installeur/generer-guide-pdf.sh` en fait le PDF livré par l'installateur.
  **Quand tu changes le comportement d'un écran, mets à jour son chapitre du guide** ; je régénère le PDF (le script de construction
  prévient s'il est périmé).

- **2026-10-28** (`7d287f9`) — **tour de sécurité avant l'installateur**. Sous Windows, le trousseau Data Protection (clé de la base,
  session « rester connecté ») est scellé par DPAPI au compte Windows (`Client.Data/TrousseauClesPoste`) : avant, ses clés étaient en
  clair à côté de la base. La clé d'un poste existant passe dans le nouveau trousseau sans perte. **Nouveau poste : données toujours
  dans `%LOCALAPPDATA%\GenieSoft`** (`DossierDonneesLocal.Choisir`), jamais à côté du programme ; un poste dont la base y est déjà la
  garde. **Règle pour tes ajouts : n'écris jamais de fichier dans `AppContext.BaseDirectory`, toujours dans
  `DossierDonneesLocal.Resoudre()`.** `client.settings.json` refuse une Api en `http://` (sauf localhost). Manifeste : `asInvoker`.

- **2026-10-28** (`845d147`) — **rattachement refusé si la base du poste contient déjà une autre école** (`Client.Data/ContenuPosteLocal`,
  vérifié par `RattachementPosteViewModel.ConfirmerAsync` avant toute écriture). Cas réel : `poste.json` effacé, base gardée.

- **2026-10-28** (`76a1ece`, `cdc46c3`, `dc1e2f2`) — **rattachement d'un poste à son école par code**, préparation de l'installateur.
  Serveur : table `code_rattachement_etablissement` (propre au serveur, jamais synchronisée), code créé par l'amorçage
  (`AmorcerEtablissementResult.CodeRattachement`), attribué au démarrage aux écoles existantes (`AttributionCodesRattachement`),
  `GET api/rattachement/{code}` anonyme et limité par IP (ajouté à `ProtectionParDefautTests`). Tableau de bord : code affiché sur
  la fiche et après la création. Poste : `ConfigurationClient` lit l'adresse de l'Api dans `client.settings.json` et l'école dans
  `poste.json` du dossier de données (l'ancien `EtablissementId` reste lu) ; `EstRattache`, `Rattacher(id)` ;
  `EcrireEtablissementId` **supprimé** (remplacé par `EnregistrerRattachement`) ; `PreferencesLocales` dans le dossier de données.
  Nouvel écran `Views/Auth/RattachementPosteView` ; `MainViewModel` démarre dessus si le poste n'est pas rattaché.
  **Migration serveur à appliquer au déploiement.**

- **2026-10-27** (`3ce63d9`) — **anomalies de synchronisation** (signalées par Sidikou : photoeleve/cartescolaire « non supportée »,
  acceptations « chacun ne peut enregistrer que sa propre… »). `ServiceSynchronisationArrierePlan` ne synchronise plus si le jeton
  gardé n'est pas celui de la personne connectée (cas d'une connexion hors ligne après un autre compte) ; `ServiceDeconnexion`
  efface ce jeton ; changement de mot de passe : jeton gardé mis à jour. `MoteurSynchronisation.SynchroniserAsync` a un paramètre
  optionnel `utilisateurConnecte`. Nouveau `Contracts/Synchronisation/MotifsRejetSynchronisation` : ces deux motifs ne mettent
  plus en quarantaine, et les lignes déjà bloquées pour eux repartent. **Aucun fichier UI touché.** « Non supportée » = l'Api en
  ligne est plus ancienne que ton lot carte scolaire : redéployer l'Api.

- **2026-10-27** (`9300aa6`) — **dashboard, fiche pays retouchée** (demandé par Sidikou) : exemples préfixés « ex. » et pâles,
  sélecteur de couleur, aperçu mis à jour pendant la saisie (script en bas de `FichePays.cshtml`, `@section Scripts`), barre
  d'actions collante. `_Layout.cshtml` rend maintenant `@await RenderSectionAsync("Scripts", required: false)`. Aucun changement
  de logique ni de validation côté serveur. Captures : `PLAN/ReferentielPays/`.

- **2026-10-27** (`55351dc`) — **documents d'enseignant revérifiés par le serveur** : nouvelle règle `Domain/Regles/ReglesDocumentEnseignant`
  (format reconnu au contenu, extension cohérente, nom nettoyé, 10 Mo). Le constructeur de `DocumentEnseignant` et
  `DeposerDocumentEnseignantCommand` **n'ont plus de paramètre `TypeContenu`** : il est déduit des octets. Côté poste,
  `ValidationDocumentEnseignant` applique les mêmes règles ; il pourrait à terme appeler `ReglesDocumentEnseignant` au lieu de les dupliquer.

- **2026-10-27** (`c58b30f`) — **boutons Retour et boutons inertes, dans ta zone** (demandé par Sidikou) : nouveau type
  `Services/OrigineNavigation` (même principe que `OrigineBulletin`) ; `ContexteFicheEleve.Ouvrir(eleve, origine)` remplace
  `ContexteFicheEleve.Prochain = …` pour **entrer** dans la fiche (liste, présences), `ContexteRecu.Ouvrir(id, origine)` pour le reçu,
  `ContexteFicheClasse.Origine`. Fichiers touchés : `ClassesFiche*` (bouton retour enfin branché), `RecuViewModel/View`,
  `ElevesFiche*`, `CertificatViewModel`, `PortailEleve*`, `PortailParentView`, `PresencesViewModel`, `FinancesViewModel`,
  `DocumentsViewModel`, `ElevesListeViewModel`, `TableauDeBordEnseignantViewModel`. **Rebase avant de pousser.**
  **Pour toi, carte scolaire** : `CarteScolaireViewModel.RetourFiche` a le même défaut que le certificat — il ne repose pas
  l'élève, donc la fiche rouverte est vide. Il suffit de garder l'`EleveLigne` reçue et de faire `ContexteFicheEleve.Prochain =
  eleve;` avant de naviguer (voir `CertificatViewModel.RetourFiche`). Je n'y ai pas touché, puisque tu travailles dessus.

- **2026-10-26** (`2ccacf9`) — **conditions d'utilisation** : textes dans `src/GenieSoft.Client/GenieSoft.Client/Juridique/`
  (conditions + politique de confidentialité, inclus dans le programme), écran d'acceptation après la connexion, fenêtre de lecture
  depuis la connexion et Compte et sécurité. Nouvelle entité synchronisée `AcceptationConditions` (migration `AjoutAcceptationConditions`,
  serveur + poste : **26 migrations locales**) ; le serveur n'accepte que la propre acceptation de celui qui pousse. **Changer un mot du
  texte des conditions = changer `DocumentsLegauxClient.VersionConditionsUtilisation`**, sinon personne ne le réaccepte. Voir aussi
  l'exception de la section 3 (gabarit des cases à cocher).

- **2026-10-25** (`6c3666c`) — **Api fermée par défaut** : `FallbackPolicy` (utilisateur connecté) dans `Program.cs`, et nouveau
  test `ProtectionParDefautTests`. **Pour toi** : si tu ajoutes un contrôleur ou une action, mets-lui un `[RequierPermission(...)]`
  (ou `[Authorize]`), sinon le test échoue. Une nouvelle porte `[AllowAnonymous]` doit être ajoutée à la liste du test, et c'est une
  décision de sécurité à me signaler.

- **2026-10-25** (`bbfdc64`) — **vulnérabilités NuGet** : tous les paquets Microsoft passent de 10.0.12 à **10.0.13**
  (`Directory.Packages.props` du poste et les `.csproj` serveur), à cause de `System.Security.Cryptography.Xml/.Pkcs` (5 avis
  de déni de service, tirés par DataProtection dans le poste). Testcontainers passe en **4.16** (SSH.NET corrigé, tests
  seulement) ; `new PostgreSqlBuilder("postgres:16-alpine")` remplace l'ancien constructeur sans image, devenu obsolète.
  **Pour toi** : fais un `git pull` et un `dotnet restore` ; n'ajoute aucun paquet Microsoft en 10.0.12.

- **2026-10-25** (`e33302c`, chantier « mot de passe oublié », lot 4 — récupération assistée) — le support GénieSoft
  réinitialise un **administrateur** depuis le dashboard (fiche établissement › Administrateurs › « Réinitialiser… ») :
  motif obligatoire, case « identité vérifiée par un canal indépendant », mot de passe temporaire de **24 h** affiché une seule
  fois, journal d'audit de l'établissement (`reinitialisation_par_support`). Api : `POST api/etablissements/{id}/administrateurs/
  {utilisateurId}/reinitialisation-mot-de-passe` (clé `X-Cle-Dashboard-Etablissements`). Migrations `AjoutReinitialisationParSupport`
  (serveur + poste) et `AjoutVueDashboardAdministrateurs` (serveur : vue sans hash lisible par `dashboard_lecture`, toujours aucun
  droit sur `utilisateur`). Poste : bandeau d'avertissement à la première connexion qui suit. Tests : Domain 1080, Application 665,
  Infrastructure 55, Api 98, Client.Data 212, Client 2614, Dashboard 53.

- **2026-10-24** (`73a012b`) — connexion du poste : réessai automatique quand l'Api hébergée (Render) se réveille (502/503/504),
  messages exacts (« Serveur injoignable », poste jamais synchronisé) au lieu de « mot de passe incorrect » ; touche
  `ServiceApiBase`/`ServiceAuthentification`/`ServiceAuthLocale`/`ConnexionViewModel`/`ConnexionView.axaml`.

- **2026-10-24** (`cfbde23`) — **dashboard de contrôle** : vérification en deux étapes (TOTP) de l'opérateur, nouvelles pages
  `Verification` et `ActiverDoubleAuthentification`, paquet QRCoder 1.6.0, session 30 min. **À la mise en service** : poser
  `CompteAdmin__SecretDoubleAuthentification` sur Render (la page d'activation donne la valeur), sinon le dashboard reste fermé.

- **2026-10-24** (`3b86aba`, `feeeafc`, `43945a0`, branche `integration/fusion-2026-09-22`, chantier « mot de passe oublié »,
  lot 2 — codes de secours) — 10 codes à usage unique par administrateur, empreintes seulement, table `code_secours` **propre au
  serveur** (pas de migration côté poste). Nouveaux endpoints `GET/POST /api/utilisateurs/moi/codes-secours` et
  `POST /api/auth/recuperation`. **Ta zone, touchée** : `Views/Auth/MotDePasseOublieView.axaml` (réécrite, c'était une
  maquette), `ConnexionView.axaml` (le lien « Mot de passe oublié ? » navigue au lieu d'ouvrir une bulle),
  `PremiereConnexionView.axaml` (panneau de gauche réel au lieu de « Complexe Scolaire Le Sahel » en dur),
  `MainViewModel.cs` (deux clés de navigation, « connexion » et « mot-de-passe-oublie »), `ParametresSecuriteView.axaml`
  (nouvelle carte « Codes de secours »), nouvelles modale `GenererCodesSecoursView` et feuille `FeuilleCodesSecoursView`.
  `FichiersImpressionBulletins.EcrireAsync/Purger` acceptent une durée de vie (défaut inchangé). Chargeur partagé du panneau de
  gauche des écrans d'accès : `PanneauEtablissementAcces`. Tests : Domain 1077, Application 659, Api 95, Client vert.

- **2026-10-24** (`1f8a933`, `a5d2ed2`, `92628c5`, branche `integration/fusion-2026-09-22`, chantier
  « mot de passe oublié », lot 1 — voir l'exception de la section 3) — (1) **les mots de passe
  s'affichaient en clair dans toute l'application** : `Champs.axaml` transmet enfin `PasswordChar`
  au présentateur ; (2) connexion à réponse unique (inconnu/verrouillé/mauvais mot de passe
  indiscernables, désactivé et suspendu dits seulement avec le bon mot de passe) + limite par IP sur
  `/api/auth/login` ; (3) tampon de sécurité dans le jeton (sessions coupées après changement ou
  réinitialisation de mot de passe, désactivation, changement de rôle) — **`POST /api/utilisateurs/moi/mot-de-passe`
  répond 200 + nouveau jeton** (avant : 204) ; (4) mot de passe temporaire valable 72 h ; (5) la
  réinitialisation d'un compte exige le mot de passe de l'administrateur — **`POST /api/utilisateurs/{id}/reinitialiser-mot-de-passe`
  attend maintenant un corps `{ motDePasseAdministrateur }`**, nouvelle modale
  `ReinitialiserMotDePasseViewModel` branchée dans `UtilisateursListeViewModel`/`UtilisateursFicheViewModel`
  (ta zone) ; (6) un mauvais mot de passe actuel répond 400 (avant 401, lu « session expirée »).
  Migration `AjoutTamponSecuriteEtExpirationMotDePasseTemporaire` (serveur + poste). Tests : Domain 1069,
  Application 651, Api 92, Client.Data 212, Client 2580/2581 — aucune régression.

- **2026-10-24** (`49bf847`, branche `integration/fusion-2026-09-22`, réponses aux questions
  factuelles Q3-Q6 de `PLAN/RECOMMANDATIONS.md`) — 3 bugs réels trouvés et corrigés à partir des
  réponses de l'utilisateur, aucun rapport avec le travail en cours côté UI/Services (lecture
  seule de ta zone pour investiguer, écriture dans des fichiers que tu n'as pas en cours) :
  (1) **quarantaine "utilisateur" (Q4)** — `ServiceAuthLocale` met à jour `DerniereConnexion` à
  chaque connexion hors-ligne par un `SaveChanges` normal, qui finissait dans l'Outbox, rejeté par
  le serveur (gestion des comptes réservée à ses endpoints dédiés) puis mis en quarantaine après 3
  tentatives — à CHAQUE connexion hors-ligne, motif exact donné par l'utilisateur. Corrigé à la
  source : `OutboxSaveChangesInterceptor` n'enfile plus jamais `utilisateur`/`utilisateurrole`/
  `appareil`, que le serveur refuse par conception ; (2) **plantage de l'app** (signalé avec Q4) —
  `ModifierEleveViewModel.EnregistrerAsync` ne rattrapait pas le `DomainException` d'un refus
  `GardeDroits`, qui fermait toute l'application ; balayage de tout `ViewModels/` qui a trouvé
  3 autres écrans avec le même défaut (`StageViewModel`, `AjouterTuteurViewModel`,
  `GenererDocumentViewModel`), tous corrigés ; (3) **réactivation élève sans effet (Q5)** —
  `ChangementStatutEleve.ReactiverAsync` choisissait le statut par son CODE "ACTIF" sans vérifier
  `CompteCommeActif` sur cette branche, rendant la réactivation silencieusement inopérante si ce
  statut est mal configuré. Détail complet : `PLAN/PROGRESSION.md`. Tests : `GenieSoft.Client.Tests`
  2569/2570 (1 ignoré, pré-existant), `GenieSoft.Client.Data.Tests` 212/212 — aucune régression.

- **2026-10-20** (`f3080e4`, branche `integration/fusion-2026-09-22`, EXCEPTION PONCTUELLE
  Point 7.1 ci-dessus) — Point 7.1 (fiche classe) : carte "Présence aujourd'hui" calcule le
  vrai décompte du jour via `IPresenceRepository` (présents/effectif/taux/détail
  absents-retards réels, plus de "8/10", "96,4 % établissement" ni "5 septembre 2026" en
  dur) — distingue "aucun appel fait" de "0 % de présence". Nouveau `ContextePresencesClasse`
  (même patron que `ContexteEmploiDuTempsClasse`) : "Faire l'appel" navigue désormais vers
  l'écran Présences réel (Point 11) avec cette classe présélectionnée, au lieu d'être inerte.
  "Imprimer la liste" retiré (aucune capacité d'impression réelle dans ce projet). Reste de ce
  point (résumé "Emploi du temps", bloqué sur le Point 8) non traité. Aucune nouvelle
  permission/migration. Suite `Client.Tests` (2152/2153, 1 ignoré sans rapport) verte.

- **2026-10-20** (`8aad66a`, branche `integration/fusion-2026-09-22`, EXCEPTION PONCTUELLE
  Point 2 ci-dessus) — Point 2 (Notes & Bulletins), lot 1/4 : rendu de bulletin piloté par
  gabarit. Nouveau `SchemaMisePageBulletin` (Client) interprète enfin `GabaritBulletin.
  ConfigurationMisePage` (jamais lu jusqu'ici) ; 2 gabarits système seedés ("Général (avec
  rang)"/"Professionnel (sans rang)") calqués sur les 2 bulletins exemples de l'audit.
  `Bulletin.GabaritBulletinId` trace quel gabarit a servi à chaque génération.
  `BulletinView`/`BulletinViewModel` : lettre d'en-tête et signataire réels (établissement
  connecté, plus de placeholder "Complexe Scolaire Le Sahel"), colonnes Moy. classe/Rang par
  matière et rang global désormais affichés (déjà calculés, jamais montrés), bloc Décision.
  Nouvelle chaîne Client `IGabaritBulletinRepository` (HTTP + SQLite local) : le Client ne
  pouvait lire aucun gabarit avant ce lot. Bug latent corrigé en préalable : `MigrationsLocales`
  (pont SQLite pour bases très anciennes) n'avait aucune étape pour les 4 tables de bulletin ni
  pour classe/utilisateur/inscription/periode_notation — nouvelle Etape16. Migration scindée en
  2 (colonne+seed, puis FK+index) — voir la note juste au-dessus. Suites `Domain` (926/926),
  `Application` (559/559), `Infrastructure` (55/55), `Api` (88/88), `Client.Data.Tests`
  (211/211), `Client.Tests` (2149/2150, 1 ignoré sans rapport) vertes.

- **2026-10-19** (`bd2d43d`, branche `integration/fusion-2026-09-22`, EXCEPTION PONCTUELLE
  Point 13.2 ci-dessus) — Point 13.2 (Finance) : traçabilité des assignations. Nouvelle
  `ObtenirAssignationsParEleveQuery`/`Handler` (Application) + `GET /api/echeanciers/
  assignations-par-eleve` (Api) + `ObtenirAssignationsParEleveAsync` (Client) : une ligne par
  élève ACTIF avec son nombre d'échéanciers, 0 compris — corrige une impasse réelle du tableau
  "Paiements" existant (un élève jamais assigné n'y apparaissait dans aucune ligne). Nouvel
  onglet "Assignations" dans `FinancesView`/`FinancesViewModel` (recherche, case "Jamais
  assigné uniquement", pagination 20/page). Périmètre simplifié par rapport à l'audit (voir
  PLAN/PROGRESSION.md). Aucune nouvelle permission/migration : réutilise `echeancier.
  consulter`. Suites `Application` (559/559), `Api` (88/88), `Client.Tests` (2146/2147,
  1 ignoré sans rapport) vertes.

- **2026-10-19** (`c2b2f3c`, branche `integration/fusion-2026-09-22`, EXCEPTION PONCTUELLE
  Point 13.1 ci-dessus) — Point 13.1 (Finance) : assignation multi-périodes livrée bout en
  bout (`AssignerFraisViewModel`/View — liste à cocher `PeriodesChoix`, chaque période avec
  sa propre échéance, un seul montant partagé) ; paiement groupé livré côté backend/service
  seulement (`CreerPaiementsCommand`, `POST /api/paiements/lot`, `CreerPaiementsAsync`), la
  refonte UI de "Enregistrer un paiement" restant à faire. Aucune nouvelle permission/
  migration : réutilise `echeancier.creer`/`paiement.creer`. Suites `Application` (557/557),
  `Api` (88/88), `Client.Tests` (2143/2144, 1 ignoré sans rapport) vertes.

- **2026-10-19** (`d1a7c5f`, branche `integration/fusion-2026-09-22`, EXCEPTION PONCTUELLE
  Points 12.1/12.2/12.3 ci-dessus) — Points 12.1/12.2/12.3 (Examens, le 12.4 — historique —
  était déjà traité) : `SessionExamen.AnnulerTransmission`/`AnnulerConvocation` (retour en
  arrière, ne touchent jamais les candidats), nouvelle commande `AjouterClasseSessionExamen`
  (utilisable avant transmission), nouvelle requête/commande de détection automatique des
  inscriptions. Aucune nouvelle permission ni migration : chaque nouvelle commande réutilise
  la permission de l'action qu'elle prolonge/annule. Suites `Domain` (925/925), `Application`
  (545/545), `Api` (88/88), `Client.Tests` (2140/2141, 1 ignoré sans rapport) vertes. Au
  passage : `geniesoft-local.db` (fichier SQLite partagé par les tests `*Local*Tests.cs`,
  artefact de build jamais suivi par git) avait accumulé 30 `TypeFrais` au fil des exécutions
  répétées de la suite pendant cette session, faisant échouer `ServicesFraisTests` — supprimé
  (se régénère vide au prochain accès), sans rapport avec ces 3 points.

- **2026-10-19** (`3069720`, branche `integration/fusion-2026-09-22`, EXCEPTION PONCTUELLE
  Point 6 ci-dessus) — Point 6 : correctif posé à l'hôte du ModalHost (`MainView.axaml`)
  plutôt que modale par modale — un `ScrollViewer` enveloppe désormais le `ContentControl`
  de `ModalActif`, bornant sa hauteur à la fenêtre au lieu de celle de son contenu. Corrige
  "ModifierEnseignantView"/"ModifierEleveView"/"ModifierClasseView"/"CreneauEdtView" qui
  n'avaient ni `MaxHeight` ni `ScrollViewer` propre et pouvaient pousser leurs boutons hors
  écran. Aucune modale individuelle modifiée. Suite `Client.Tests` verte (2130/2131, 1
  ignoré sans rapport).

- **2026-10-19** (`3792843`, branche `integration/fusion-2026-09-22`, EXCEPTION PONCTUELLE
  Point 9.1 ci-dessus) — Point 9.1 : même diagnostic et même correctif que Point 10.1
  (Matière) — `EfStageRepository`/`LocalStageRepository` ne filtrent plus "!EstSupprime"
  (un stage archivé était introuvable, y compris pour le réactiver), nouvelle commande
  `ReactiverStage` + endpoint, filtre "Archivés" et bouton "Réactiver" sur l'écran Liste des
  stages (pas de fiche dédiée pour Stage). Corrige au passage 2 régressions pré-existantes
  trouvées en testant ce point : le compte de migrations EF locales resté à 17 après l'ajout
  de la migration du Point 7.5 (désormais 18), et un test qui verrouillait l'ancien
  comportement (archivé = introuvable). Suites `Application` (515/515), `Api` (88/88),
  `Infrastructure` (55/55), `Client.Tests` (2128/2129, 1 ignoré sans rapport) et
  `Client.Data.Tests` (209/209) vertes.

- **2026-10-19** (`3257f86`, branche `integration/fusion-2026-09-22`, EXCEPTION PONCTUELLE
  Point 5.2 ci-dessus) — Point 5.2 : import CSV tolérant au séparateur (';'/','/tabulation,
  auto-détecté), à l'encodage (BOM UTF-8/UTF-16, repli Windows-1252), à l'absence d'en-tête
  (détectée plutôt que systématiquement sautée), à plusieurs formats de date (ISO, JJ/MM/AAAA,
  JJ-MM-AAAA, repli MM/JJ/AAAA) et à des abréviations de sexe (M/F/H/Homme/Femme/Garçon/Fille).
  Corrige le constat réel "énormément d'erreurs partout" sur des fichiers Excel non conformes
  au modèle exact. Client uniquement. Suite `Client.Tests` verte (2124/2125, 1 ignoré sans
  rapport).

- **2026-10-19** (`6dc7180`, branche `integration/fusion-2026-09-22`, EXCEPTION PONCTUELLE
  Point 5.3 ci-dessus) — Point 5.3 : retrait du bandeau "N élève(s) archivé(s) récemment"
  (demandé explicitement par l'utilisateur, pas seulement l'audit) — la réactivation reste
  accessible via le filtre Inactifs. `EleveLigne.EstEnCoursDeReactivation` retirée avec,
  devenue orpheline. Suite `Client.Tests` verte (2106/2107, 1 ignoré sans rapport).

- **2026-10-19** (`dae8a57`, branche `integration/fusion-2026-09-22`, EXCEPTION PONCTUELLE
  Point 11.2 ci-dessus) — Point 11.2 : le Registre des absences ne proposait "Marquer comme
  justifiée" que pour les lignes "En attente" (changé pour couvrir aussi "Non justifiée"), et
  les deux commandes de justification ne rappelaient jamais le filtre après succès — une
  ligne juste justifiée restait affichée comme si de rien n'était. Client uniquement, aucun
  changement Application/Api. Suite `Client.Tests` verte (2108/2109, 1 ignoré sans rapport).

- **2026-10-19** (`5a1575a`, branche `integration/fusion-2026-09-22`, EXCEPTION PONCTUELLE
  Point 7.3 ci-dessus) — Point 7.3, Client : `ModifierClasseViewModel.EnregistrerAsync`
  archive désormais l'ancienne affectation titulaire AVANT de créer la nouvelle, quand la
  sélection change — `ClasseCarte` gagne `TitulaireAffectationId` pour le savoir. Test de
  non-régression reproduisant exactement la cause racine du bug. Suite `Client.Tests` verte
  (2106/2107, 1 ignoré sans rapport).

- **2026-10-19** (`953ebdc`, branche `integration/fusion-2026-09-22`) — Point 7.3,
  Application/Api : correctif minimal du bug « changer l'enseignant/la matière d'une classe
  n'est pas pris en compte » — nouvelle commande `ArchiverAffectationEnseignant` + endpoint,
  `ObtenirAffectationsEnseignantsHandler` filtre désormais les affectations archivées. Le
  correctif de fond (sélection multiple, Point 7.2) reste un chantier séparé. Suites
  `Application` (513/513) et `Api` (88/88) vertes.

- **2026-10-19** (`bac271c`, branche `integration/fusion-2026-09-22`, EXCEPTION PONCTUELLE
  Point 10.1 ci-dessus — zone ViewModels/Matieres + Services) — Point 10.1, Client : `ReactiverCommand`
  câblé sur `MatieresListeViewModel`/`MatieresFicheViewModel`, segmented control de statut,
  et filtre `!EstSupprime` sur les 5 ViewModels qui proposent une matière en sélection pour
  du nouveau contenu (titulaire de classe, créneau EDT, matières enseignées d'un enseignant).
  Suite `Client.Tests` verte (2105/2106, 1 ignoré sans rapport).

- **2026-10-19** (`337e6a1`, branche `integration/fusion-2026-09-22`) — Point 10.1, Application/
  Api/Infrastructure : `EfMatiereRepository` ne filtre plus "!EstSupprime" (sans quoi aucune
  réactivation n'était possible — une matière archivée devenait introuvable, y compris par le
  handler censé la réactiver). Nouvelle commande `ReactiverMatiere` + endpoint, et 8 handlers
  qui référencent une matière pour du contenu NOUVEAU gagnent un garde explicite contre
  l'archivage. Suites `Application` (508/508) et `Api` (88/88) vertes.

- **2026-10-19** (`9411c18`, branche `integration/fusion-2026-09-22`) — Point 1 (zone
  ViewModels/Views Parametres) : renommage d'affichage pour lever la collision de
  vocabulaire entre les deux "périodes" (Académique "Périodes pédagogiques", Frais
  "Rythmes de paiement") — aucun changement de modèle de données. Suite `Client.Tests`
  verte (2098/2099, 1 ignoré sans rapport).

- **2026-10-19** (`2744fa3`, branche `integration/fusion-2026-09-22`) — correctif
  immédiat : `PresentationSecuriteTests` avait détecté que `LibellesAudit` (vue Journal
  d'audit) ne connaissait pas encore les 3 nouveaux codes d'action du commit précédent
  — ajoutés, avec au passage les libellés des 2 nouveaux modules et 3 nouvelles entités.
  Suite `Client.Tests` complète repassée au vert après ce correctif (2098/2099, 1 ignoré).

- **2026-10-19** (`cf59b82`, branche `integration/fusion-2026-09-22`) — mécanisme
  transverse Historique, Point 12.4 (zone Application uniquement) : les 4 handlers du
  module Examens (`CreerSessionExamen`, `ExporterListeCandidats`, `MarquerCandidatsConvoques`,
  `EnregistrerResultatCandidat`) écrivent désormais dans `IJournalAuditRepository`. Nouveaux
  `ModulesAudit.Examen`, `ActionsAudit.{Transmission,Convocation,EnregistrementResultat}`.
  Suite `Application` verte (498/498).

- **2026-10-19** (`3b53c5b`, branche `integration/fusion-2026-09-22`, EXCEPTION PONCTUELLE
  ci-dessus) — mécanisme transverse Historique, Point 8.2 : `CreerCreneauHandler`/
  `ModifierCreneauHandler`/`ArchiverCreneauHandler` (Application) et `ServiceCreneauxEdtLocal`
  (zone Services/*.cs) écrivent désormais dans le journal d'audit — `CreneauEdt.Modifier`
  réaffectait les champs sans laisser de trace des anciennes valeurs. Nouveau
  `ModulesAudit.EmploiDuTemps`. Suites `Application` (498/498) et `Api` (88/88) vertes.

- **2026-10-19** (`80570ea`, branche `integration/fusion-2026-09-22`) — Point 7.5, UI
  (zone ViewModels/Classes + Views/Classes, EXCEPTION PONCTUELLE ci-dessus) : le menu "…"
  de `ClassesListeView` et `ClassesFicheView` gagne de vraies commandes Archiver/Réactiver
  (`ArchiverClasseCommand`/`ReactiverClasseCommand`, `ArchiverCommand`/`ReactiverCommand`),
  un segmented control `FiltreStatutClasse` (Toutes/Actives/Archivées), et un badge de
  statut sur la carte/l'en-tête de fiche. Le bouton "Archiver la classe" de la fiche était
  inerte depuis sa transcription d'origine. 2 nouveaux fichiers de test. Suite
  `GenieSoft.Client.Tests` verte (2095/2096, 1 ignoré sans rapport).

- **2026-10-19** (`3417292`, branche `integration/fusion-2026-09-22`) — Point 7.5, lecture
  (zone Application + Services/*.cs) : `ClasseDto`/`ObtenirClassesHandler`/`ServiceClasses`/
  `ServiceClassesLocal` renvoient désormais `EstSupprime` — préalable à l'UI ci-dessus, sans
  quoi la liste n'avait aucun moyen de savoir quelle classe est archivée.

- **2026-10-19** (`fadfa45`, branche `integration/fusion-2026-09-22`) — Point 3.1.A (zone
  Services/*.cs — UtilisateursNouveauViewModel) : le panneau de succès après création d'un
  compte affiche maintenant l'identifiant de connexion réel (`IdentifiantCree`, nouveau), pas
  seulement le nom complet (`NomUtilisateurCree` renommé `NomCompletCree`). Cause racine
  prouvée au Point 3.1 : un admin transmettait le nom complet comme identifiant, provoquant
  "identifiants incorrects". Suite verte (2085/2086, 1 ignoré sans rapport).

- **2026-10-19** (`d73eecb`, branche `integration/fusion-2026-09-22`) — Point 3.2, lot 6
  (zone Application, pas Services/*.cs) — **Point 3.2 de l'audit entièrement traité.**
  `PousserChangementsHandler` revalide désormais une permission métier précise pour les
  14 tables sécurisées côté client dans les lots 1-5, fermant le dernier contournement
  possible (un client modifié/recompilé qui ignorerait `GardeDroits`). `PousserChangementsCommand`
  porte un nouveau champ `Permissions`. Un lot 7 futur étendra la même revalidation aux
  ~19 services déjà conformes avant ce chantier (Eleve/Enseignant/Note/Evaluation inclus) —
  pas encore fait. Suites `Application` (483/483) et `Api` (88/88) vertes.

- **2026-10-19** (`ae16612`→`57cfb2d`, branche `integration/fusion-2026-09-22`) — Point 3.2,
  lot 5 (Bulletins, SessionsExamen) — **dernier lot côté Services/*.cs**, tous traités. Suite
  verte (2084/2085, 1 ignoré sans rapport). Reste le lot 6, zone Application
  (`PousserChangementsHandler`), pas Services.

- **2026-10-19** (`5d9f6b3`→`1e62b85`, branche `integration/fusion-2026-09-22`) — Point 3.2,
  lot 4 (CoefficientsMatiere, AffectationsEnseignants, DocumentsGeneres, Inscriptions) : même
  traitement que les lots précédents, 5 constantes, 5 gardes, 5 tests. Suite verte (2079/2080,
  1 ignoré sans rapport).

- **2026-10-19** (`3811eda`→`ac6240d`, branche `integration/fusion-2026-09-22`) — Point 3.2,
  lot 3 (Emploi du temps). **Bug serveur trouvé et corrigé au passage** : la permission
  `creneau_edt.archiver` était exigée par `CreneauxEdtController` depuis sa création mais
  n'avait jamais été seedée — accordée à AUCUN rôle, même Administrateur. Ajoutée (id `...164`)
  et accordée à l'admin, **en dernière position du tableau** de `RolePermissionConfiguration.cs`
  (jamais au milieu — voir le commentaire ajouté au commit, ça régénérerait les Guids de toutes
  les lignes suivantes). Migration générée pour Infrastructure ET Client.Data. Puis `GardeDroits`
  posé sur `ServiceCreneauxEdtLocal` comme les lots précédents. Suite complète verte partout
  (Client/Infrastructure/Persistence.Commun/Client.Data).

- **2026-10-19** (`48a765e`→`5d2dc2e`, branche `integration/fusion-2026-09-22`) — Point 3.2,
  lot 2 (Classes, Matières, Stages) : même traitement que le lot 1 ci-dessous, sur les 8
  méthodes mutantes de `ServiceClassesLocal`/`ServiceMatieresLocal`/`ServiceStagesLocal`.
  Noté au passage et laissé hors périmètre (documenté dans le commentaire du code) :
  `Classe` n'a aucune commande Archiver/Réactiver à ce jour. Suite complète : 2071/2072
  (1 ignoré, sans rapport), aucune régression. Plan :
  `docs/superpowers/plans/2026-10-19-gardedroits-services-locaux-lot2-classes-matieres-stages.md`.

- **2026-10-19** (`c654485`→`63b507d`, branche `integration/fusion-2026-09-22`) — **Phase 2 de l'audit
  `PLAN/RECOMMANDATIONS.md` démarrée** (validée par l'utilisateur ce jour). Point 3.2, lot 1 (Finances) :
  `GardeDroits.Exiger` posé sur les 8 méthodes mutantes de `ServiceEcheanciersLocal`,
  `ServiceDepensesLocal`, `ServiceCategoriesDepenseLocal`, `ServiceModesPaiementLocal` (jusqu'ici
  aucune de ces 4 écritures locales ne vérifiait de permission — seul le masquage UI, contournable
  hors-ligne). 7 nouvelles constantes dans `CodesPermission.cs`, 8 nouveaux tests « sans la permission
  → refus ». Plan détaillé dans `docs/superpowers/plans/2026-10-19-gardedroits-services-locaux-lot1-finances.md`,
  état d'avancement de la Phase 2 dans `PLAN/PROGRESSION.md` (nouveau fichier, à lire en cas de reprise).
  Suite complète `GenieSoft.Client.Tests` : 2063/2064 (1 ignoré, sans rapport), aucune régression.
  **Si tu touches toi aussi Échéanciers/Dépenses/Catégories de dépense/Modes de paiement en local,
  rebase sur ce commit** — sinon même risque de perte de contenu que la régression de fusion ci-dessous.

- **2026-10-19 00:07** (`d41a03b`, branche `integration/fusion-2026-09-22`) — **Correctif de régression**
  (pas un nouveau chantier) : la fusion du 2026-10-18 (`21d32b2`, qui a réconcilié
  `main` avec ton commit `3a3a703`) avait perdu du contenu des deux côtés sur les
  fichiers en conflit. `CodesPermission.cs` : tes 19 constantes (Eleve/Enseignant/
  Evaluation) ET les 9 "Consulter" de main (sous-projet 1) avaient disparu —
  `ServiceElevesLocal.cs` référençait des constantes inexistantes, **la branche
  ne compilait plus du tout**. `LibellesAudit.cs` : `Analyser()` mélangeait
  `yield return`/`return` (invalide en C#) et avait perdu tout ton pipeline
  d'épuration JSON (décodage Unicode, troncature, filtrage des GUID/drapeaux).
  `ServiceElevesLocal/EnseignantsLocal/EvaluationsLocal.cs` : tes appels à
  `JournalAuditDecisions.Ajouter` utilisaient encore l'ancienne signature à
  chaîne brute (corrigée sur `main` le 2026-10-17 pour écrire du JSON, sinon
  rejeté par la colonne `jsonb` de Postgres à la synchro) — convertis en
  dictionnaires. Restauré tout ce qui existait des deux côtés, sans rien choisir
  entre les deux. Tes propres tests qui vérifiaient l'ancien format texte sont
  mis à jour pour vérifier le JSON réellement produit. 4 assertions de comptage
  de migrations EF (figées à 14/15) remontées à 16 pour tes 2 migrations.
  **Les 7 suites de tests du dépôt sont vertes (~3811 tests)** — rien d'autre
  n'a été touché. Si tu retravailles ces 3 fichiers de service, pars de ce
  commit, pas de ta branche d'avant la fusion.

- **2026-10-18** (`3d833d1`, branche `worktree-masquage-ecrans-non-admin-sous-projet-1`) —
  Sous-projet 1, tâche 10 (dernière du plan) : filet de sécurité bout en bout de
  la table de visibilité complète (7 lignes), tests uniquement, aucun code de
  production touché. `AppShellVisibiliteEcransTests` : nouvelle Theory couvrant
  les 2 items de sidebar (Finances/Utilisateurs) pour les 4 rôles non-admin avec
  leurs vraies permissions `Consulter` (copiées de `RolePermissionConfiguration.cs`).
  `ParametresViewModelTests` : nouvelle Theory équivalente pour les 5 onglets
  Paramètres (Général/Académique/Frais/Sécurité/Apparence). **Extension de
  périmètre pré-approuvée** : le brief de la tâche 10 ne couvrait que 2 des 7
  lignes malgré son titre « table de visibilité complète » — la Theory manquante
  sur les 5 onglets Paramètres a été ajoutée dans `ParametresViewModelTests.cs`
  (pas le fichier AppShell, qui n'a pas le helper `CreerViewModel()`).
  **Correction mécanique au code du brief** : son exemple de test AppShell
  utilisait `[Theory]` au lieu de `[AvaloniaTheory]`, ce qui provoquait une
  `InvalidOperationException` (`IWindowingPlatform` introuvable) — pas un échec
  d'assertion — car `CreerShell()` instancie une vraie `Window` Avalonia ; corrigé
  pour suivre le patron des autres tests du même fichier. Suite complète
  `GenieSoft.Client.Tests` : 1622/1622 (1 ignoré), aucune régression.

- **2026-10-17** (`03b6f21`, branche `worktree-masquage-ecrans-non-admin-sous-projet-1`) —
  Sous-projet 1, tâche 9 : `ParametresViewModel` expose `OngletVisibleGeneral`,
  `OngletVisibleAcademique`, `OngletVisibleFrais`, `OngletVisibleSecurite` et
  `OngletVisibleApparence`, et se redirige vers le premier onglet visible si
  l'onglet demandé ne l'est pas. **Corrections par rapport au plan initial** :
  Académique teste `AnneeScolaireConsulter` seul, et Sécurité `JournalAuditConsulter`
  seul. `PeriodeNotationConsulter` (Enseignant) et `AppareilConsulter` (accordé à
  tous les rôles) auraient affiché ces onglets à des rôles qui ne doivent pas les
  voir. La vue n'a pas encore de binding sur ces propriétés. 21/21 sur
  `ParametresViewModel`, 266/266 sur `Parametres`, `JournalAudit` et `AppShell`.

- **2026-10-17** (`819600a`, branche `worktree-masquage-ecrans-non-admin-sous-projet-1`) —
  Sous-projet 1, tâche 8 : `ParametresAcademiqueViewModel` et
  `ParametresFraisViewModel` exposent `AccesRefuseMessage`. **Correction par
  rapport au plan initial** : la garde Académique teste `AnneeScolaireConsulter`
  seul, et non `PeriodeNotationConsulter` aussi, car ce dernier est accordé aux
  Enseignants (saisie des notes) et rendait la garde vraie pour eux. La garde
  Frais est inchangée (3 codes, tous réservés Comptable/Admin). Les sous-ViewModels
  se chargent toujours dans leur propre constructeur : seule la visibilité du
  contenu est garantie, comme prévu par la note de portée. La vue n'a pas encore
  de binding pour `AccesRefuseMessage`. 4/4 sur `ParametresVisibiliteOngletsTests`,
  194/194 sur l'ensemble `Parametres`.

- **2026-10-17 22:46** (`32a54d9`, branche `worktree-masquage-ecrans-non-admin-sous-projet-1`) —
  Sous-projet 1, tâche 7 : `ParametresSecuriteViewModel.ActualiserAsync` refuse
  de recharger sans `journal_audit.consulter`. **Correction par rapport au
  plan initial** : la garde ne doit PAS tester aussi `appareil.consulter`
  (comme le plan le prévoyait), car ce dernier est accordé aux 4 rôles non-
  admin via `PermissionsSocleSynchronisation` (ajouté le même jour pour la
  synchro) — l'inclure aurait rendu la garde toujours vraie, donc inutile,
  pour cet écran. Un test de vue existant (`ParametresSecuriteVuesTests.cs`)
  corrigé en conséquence (l'assertion "uniquement ce poste" était devenue
  obsolète). La vue n'a pas encore de binding pour `AccesRefuseMessage` —
  le message de refus n'est donc pas encore affiché à l'écran, seulement
  exposé par le ViewModel. 41/41 sur `ParametresSecuriteViewModelTests`,
  17/19 sur `ParametresSecuriteVuesTests` (2 échecs = le même problème
  `client.settings.json` déjà noté aux tâches 4/5, sans rapport avec ce lot).

- **2026-10-17 22:22** (`0832e0e`, branche `worktree-masquage-ecrans-non-admin-sous-projet-1`) —
  Sous-projet 1, tâche 6 : `ParametresGeneralViewModel.ChargerEtablissementAsync`
  refuse de charger sans `etablissement.consulter`. Deux tests existants
  ajustés : l'un manquait la permission (cassé par le garde-fou), l'autre
  passait déjà mais seulement parce que le chargement était refusé avant
  d'atteindre le vrai test de permission de modification — accorder
  `EtablissementConsulter` lui redonne son sens initial. 32/32 sur
  `ParametresGeneralViewModelTests`.

- **2026-10-17 22:00** (`dc44df0`, branche `worktree-masquage-ecrans-non-admin-sous-projet-1`) —
  Sous-projet 1, tâche 5 : `UtilisateursFicheViewModel`/`UtilisateursNouveauViewModel`
  posent `AccesRefuseMessage` sans `utilisateur.consulter`. La fiche garde ses
  champs par défaut (ne lit pas `ContexteFicheUtilisateur.Prochain`, qui est
  quand même remis à `null` sans condition pour ne pas polluer la prochaine
  ouverture) ; le formulaire "Nouveau" n'appelle pas `ChargerRolesAsync()`.
  Un test existant mis à jour pour accorder la permission (assertions
  inchangées). 19/20 — le seul échec est le même problème d'environnement
  (`client.settings.json` absent) déjà noté aux tâches 4 et sans rapport
  avec ce lot.

- **2026-10-17 21:39** (`a5235a7`, branche `worktree-masquage-ecrans-non-admin-sous-projet-1`) —
  Sous-projet 1, tâche 4 : `UtilisateursListeViewModel.ChargerUtilisateursAsync`
  refuse de charger (aucun appel au dépôt) si le rôle connecté n'a pas
  `utilisateur.consulter` — même garde-fou que la tâche 3, même message de
  refus uniforme. Deux tests existants sans cette permission ont été mis à
  jour pour l'accorder (leurs assertions ne portent pas sur les permissions).
  11/12 sur `UtilisateursListeViewModelTests` — le seul échec restant
  (`ConstructeurParameterless_resout_via_le_conteneur_sans_exception`) est
  sans rapport avec ce lot : `client.settings.json` absent du bin de test,
  touche aussi `BulletinViewModelTests`/`PremiereConnexion`/`UtilisateursFiche`.

- **2026-10-18 01:39** (`23d1009`, branche `worktree-masquage-ecrans-non-admin-sous-projet-1`) —
  Correction demandée séparément du plan du sous-projet 1, trouvée en passant pendant sa revue
  finale : `PostesViewModel`/`ServiceAppareilsLocal` décidaient d'afficher tous les postes de
  l'établissement selon `AppareilConsulter` — devenue une permission "socle" accordée à tous les
  rôles non-admin pour la synchro (sans rapport avec ce droit-là). Tout non-admin voyait déjà la
  liste complète des postes, pas seulement le sien. Utilise `JournalAuditConsulter` à la place
  (exclusif à l'Administrateur, même code que celui qui gate tout l'onglet Sécurité). Ne touche
  pas le serveur (`AppareilsController`), hors périmètre de cette correction. Suite complète :
  1622/1622 (1 ignoré).

- **2026-10-18 01:11** (`ef66d8d`, branche `worktree-masquage-ecrans-non-admin-sous-projet-1`) —
  Revue de la correction précédente (`a8a56ff`) : le test de défilement de la barre compacte de
  Sécurité n'avait reçu que `JournalAuditConsulter`, ce qui masquait 3 des 5 onglets et plaçait
  Sécurité en 1er bouton visible — le test passait sans jamais exercer le défilement qu'il
  prétend vérifier. Lui accorde les 5 permissions "Consulter" pour que Sécurité reste réellement
  le 4e bouton d'une barre à 5 boutons visibles. Suite complète : 1622/1622 (1 ignoré).

- **2026-10-18 01:02** (`a8a56ff`, branche `worktree-masquage-ecrans-non-admin-sous-projet-1`) —
  Revue finale du sous-projet 1 (branche entière) : faille critique trouvée et corrigée. Les
  propriétés `OngletVisible*`/`AccesRefuseMessage` ajoutées aux tâches 6-9 n'étaient câblées dans
  AUCUNE vue XAML — chaque tâche l'avait noté "hors périmètre", personne ne l'avait recomposé au
  niveau du plan entier. En pratique : les 10 boutons de nav Paramètres restaient tous visibles
  pour tous les rôles, et comme Académique/Frais chargent leurs propres données dans leur
  constructeur (par design, tâche 8), un rôle non-admin pouvait cliquer sur ces deux onglets et
  voir les vraies données — exactement la fuite que ce sous-projet devait fermer. Câblé les 10
  `IsVisible` de `ParametresView.axaml`, ajouté un garde-fou dans `SelectionnerOnglet`, et affiché
  `AccesRefuseMessage` dans `ParametresAcademiqueView.axaml`/`ParametresFraisView.axaml`. Trois
  tests de vue existants (deux dans `ParametresSecuriteVuesTests.cs`, un dans
  `ParametresFraisVuesTests.cs`) ouvraient une session volontairement dépourvue de la permission
  requise pour atteindre l'onglet, dans le seul but de tester autre chose — permission accordée,
  assertions inchangées. Suite complète : 1622/1622 (1 ignoré).

- **2026-10-18 01:01** (`dc57a1d`, branche `worktree-masquage-ecrans-non-admin-sous-projet-1`) —
  Revue finale du sous-projet 1 : les deux Theory "filet de sécurité" de la tâche 10 utilisaient
  des listes de permissions synthétiques qui omettaient `AppareilConsulter`/
  `PeriodeNotationConsulter` — les deux codes dont le retrait a corrigé les tâches 7/8/9. Avec ces
  listes-là, annuler l'une des deux corrections serait passé inaperçu. Ajoutées aux listes de
  permissions de chaque rôle dans `AppShellVisibiliteEcransTests.cs` et
  `ParametresViewModelTests.cs`.

- **2026-10-17 21:24** (`a5051d2`, branche `worktree-masquage-ecrans-non-admin-sous-projet-1`) —
  Sous-projet 1, tâche 3 : `FinancesViewModel.ChargerDonneesInitialesAsync`
  refuse de charger (aucun appel aux dépôts) si le rôle connecté n'a ni
  `paiement.consulter` ni `depense.consulter` — pose `ErreurChargement` au
  message de refus uniforme à la place. Les sessions de test existantes qui
  n'avaient aucune permission ont dû être mises à jour pour accorder ces
  deux permissions, sinon le nouveau garde-fou les aurait toutes fait
  échouer. 11/11 sur `FinancesViewModelTests`.

- **2026-10-17 21:14** (`5fc85a3`, branche `worktree-masquage-ecrans-non-admin-sous-projet-1`) —
  Sous-projet 1, tâche 2 : `AppShell` retire "Finances" (sans permission
  `paiement.consulter` ni `depense.consulter`) et "Utilisateurs" (sans
  `utilisateur.consulter`) de la sidebar. Synchrone, via `RetirerElementNav`.
  Sans session ouverte, rien n'est masqué. **Premier commit UI de ce
  sous-projet** (fichier `Controls/AppShell.cs`, voir section 3). 6/6 sur
  `AppShellVisibiliteEcransTests` (nouveau fichier).

- **2026-10-17 21:06** (`9398fb0`, branche `worktree-masquage-ecrans-non-admin-sous-projet-1`) —
  Sous-projet 1 (masquage écrans Finances/Utilisateurs/Paramètres), tâche 1 :
  ajout de `GardeDroits.AutoriseUnDe(params string[])` (vrai sans session, ou
  si la session possède au moins un des codes) et de 9 constantes
  `CodesPermission` « Consulter ». Aucun changement de comportement existant.
  4/4 sur `GardeDroitsTests` (nouveau fichier). Aucun fichier UI touché.

- **2026-10-17 19:17** (`0945581`, branche `main`) — Le correctif RBAC
  (`53ced0d`) avait aussi cassé 2 tests de ce même fichier, non détectés
  avant faute d'avoir lancé la suite complète (c'est en la lançant pour
  confirmer les 2 bugs ci-dessous que je les ai trouvés) :
  `Un_utilisateur_cree_hors_ligne_sur_un_appareil_arrive_sur_un_2e_appareil_et_reste_authentifiable`
  et `Un_utilisateur_cree_via_le_repository_local_se_synchronise_et_reste_lisible_par_le_repository`
  créaient l'utilisateur (et son rôle) localement puis les poussaient —
  chemin désormais rejeté. Remplacés par la création via l'endpoint
  dédié `POST /api/utilisateurs`, même principe que pour le test
  d'appareil juste en dessous. 29/29 sur `SynchronisationBoutEnBoutTests`.
- **2026-10-17 18:53** (`4255705`, branche `main`) — Deuxième bug
  préexistant trouvé par le même balayage :
  `SynchronisationBoutEnBoutTests.Un_appareil_cree_hors_ligne_arrive_sur_un_2e_appareil_apres_synchro`
  créait un `Appareil` en local puis le poussait via la synchro
  générique — chemin rejeté intégralement depuis le correctif C1
  résiduel du 2026-10-13 (`322a9f7`). Remplacé par un test qui crée
  l'appareil via l'endpoint dédié (`POST /api/appareils`) et vérifie
  qu'il arrive sur un 2e appareil par simple pull.
- **2026-10-17 18:53** (`297ae75`, branche `main`) — **Zone `ViewModels`
  touchée** (fichier de données du design-system, pas de XAML) : en
  balayant la suite complète après les 3 correctifs ci-dessous, 1 échec
  déterministe (pas un flake) trouvé dans
  `GalerieTokensTests.LaGalerieMontreChaqueDimensionDeDimensionsAxaml` —
  `StatCardW`, ajouté à `Dimensions.axaml` le 2026-10-07 pour
  `FinancesView`, n'avait jamais été reporté dans
  `GalerieTokensViewModel.Dimensions`. Un oubli préexistant, sans
  rapport avec mes correctifs, corrigé au passage.
- **2026-10-17 18:22** (`53ced0d`, branche `main`) — Faille de sécurité
  confirmée, signalée par l'utilisateur ("un compte financier… arrive à
  désactiver le compte admin… fait tout ce que admin peut faire") :
  `ServiceUtilisateursLocal` gérait utilisateurs/rôles ENTIÈREMENT hors
  ligne, sans jamais passer par `UtilisateursController` ni ses
  `[RequierPermission]`. La synchro générique (`PousserChangementsHandler`)
  applique n'importe quel changement poussé par réflexion, gardée
  seulement par le contrôle générique `synchronisation.pousser` — aucune
  revalidation par table. Un compte Comptable pouvait donc pousser un
  changement sur `"utilisateur"` (désactiver l'admin) ou `"utilisateurrole"`
  (se promouvoir admin). Corrigé en deux temps, même raisonnement que le
  correctif C1 résiduel de l'appareil (2026-10-13) : (1) `utilisateur`/
  `utilisateurrole` rejetés intégralement au push ; (2) DI de
  `IUtilisateurRepository` basculée sur `ServiceUtilisateurs` (HTTP, déjà
  écrit mais inutilisé) — bloquer la table seule aurait rendu la gestion
  des comptes silencieusement non fonctionnelle. `ServiceUtilisateursLocal.cs`
  supprimé ; sa suite de tests (713 lignes) répartie : ~255 lignes
  redondantes avec `Application.Tests/Utilisateurs/` retirées, le reste
  (postes, lecture du journal) conservé. 465/465 `Application.Tests`,
  1588/1590 `Client.Tests` (seul échec : flake préexistant sans rapport,
  `GalerieTokensTests`, voir plus bas).
- **2026-10-17 18:21** (`b9b2cfb`, branche `main`) — Deuxième bug du même
  signalement : erreur Postgres exacte donnée par l'utilisateur
  (`22P02: invalid input syntax for type json`). `JournalAuditDecisions.Ajouter`
  recevait des chaînes `"Clé=Valeur;Clé=Valeur"` construites à la main par
  chaque appelant pour des colonnes `jsonb` — valide pour SQLite (aucune
  vérification de type), rejeté par le serveur à la synchro. Signature
  changée pour accepter des paires clé/valeur et sérialiser elle-même en
  JSON : ce bug de classe entière ne peut plus se reproduire. ~25 points
  d'appel corrigés dans 15 services locaux. **Effet de bord corrigé dans
  la même foulée, zone `ViewModels` touchée** (fichier non visuel, pas de
  XAML) : `LibellesAudit.Detail` (écran Journal d'audit) analysait ces
  valeurs en supposant l'ancien format "Clé=Valeur" — sans ce correctif,
  l'écran aurait affiché le JSON brut. Accepte maintenant les deux
  formats (JSON d'abord, ancien format en repli), aucune entrée
  existante perdue. À signaler au collègue si lui aussi touche
  `LibellesAudit.cs`.
- **2026-10-17 18:21** (`722c0b6`, branche `main`) — Premier des 3 bugs
  d'un même signalement utilisateur (compte "Comptable" créé puis testé) :
  les 4 rôles système n'avaient AUCUNE permission `synchronisation.pousser`/
  `tirer` ni `appareil`/journal-sync — un compte avec un de ces rôles ne
  pouvait jamais se synchroniser (403 Forbidden à chaque tentative). Ajout
  d'un socle partagé de 7 permissions aux 4 rôles système, migrations
  Postgres + SQLite générées, `GenieSoftLocalDbContextMigrationTests`
  (15 migrations) et nouveau test par rôle. 12/12 sur
  `Client.Data.Tests` filtré, 212/213 sur la suite complète (seul échec :
  `SynchronisationBoutEnBoutTests.Un_appareil_cree_hors_ligne_arrive_sur_un_2e_appareil_apres_synchro`,
  **préexistant et sans rapport** — ce test poussait un `Appareil` en
  création, déjà rejeté par le correctif C1 résiduel du 2026-10-13
  [`322a9f7`] ; test jamais mis à jour depuis. Signalé ici, pas corrigé.
- **2026-10-15 12:31** (`0f6ecd4`, branche `main`) — **Zone
  `ViewModels/Views/Controls` touchée, sur demande explicite de
  l'utilisateur**. Bug réel trouvé juste après l'entrée précédente :
  l'utilisateur a renvoyé une capture d'écran montrant la sidebar à
  ~680px sur une fenêtre de 1366px (quasi 50% !) avec les cartes-stat du
  tableau de bord tronquées — pas un problème de build chez lui comme je
  le pensais d'abord. Diagnostiqué avec un vrai rendu headless Avalonia
  (`CaptureRenderedFrame`, déjà utilisé par la suite de tests existante,
  voir `UseHeadlessDrawing = false` dans `TestAppBuilder.cs`) : un
  spike jetable a reproduit EXACTEMENT le bug signalé avant même
  d'écrire le correctif. Cause réelle : `{TemplateBinding
  SidebarLargeur}` posé sur `ColumnDefinition.Width` (mon commit
  précédent, `d81d3b7`) échouait silencieusement —
  `ColumnDefinition` ne fait pas partie de l'arbre visuel du
  `ControlTemplate`, pas de `TemplatedParent` résolu — la colonne
  retombant sur le défaut de `GridLength` (1\*), identique à la colonne
  de contenu juste à côté, d'où le partage 50/50. Corrigé avec un
  binding explicite (`{Binding SidebarLargeur,
  RelativeSource={RelativeSource TemplatedParent}}`), confirmé par un
  second rendu avant de répondre à l'utilisateur. **À retenir si tu
  poses un jour un binding sur un ColumnDefinition/RowDefinition dans un
  ControlTemplate : jamais TemplateBinding, toujours Binding +
  RelativeSource explicite.**
  `AppShellResponsiveTests.cs` ne vérifiait jusqu'ici que la propriété
  C# `AppShell.SidebarLargeur`, jamais la largeur réellement rendue —
  exactement pourquoi ce bug n'avait pas été détecté par les tests du
  commit précédent. Ajout d'une vérification du rendu réel
  (`ColumnDefinitions[0].ActualWidth` via le visual tree) sur 3 des 4
  tests (le 4e documente pourquoi ce n'est pas fiable en headless après
  un changement de Bounds manuel, sans rapport avec ce bug). 1085/1087
  sur toute la suite (même seul échec préexistant).
- **2026-10-15 12:04** (`d81d3b7`, branche `main`) — **Zone
  `ViewModels/Views/Controls` touchée, sur demande explicite de
  l'utilisateur**. Retouche visuelle demandée directement ("la sidebar
  est trop large") : `SidebarW` (`Dimensions.axaml`) passe de 248 à
  200px. Le prototype de référence (`PLAN/prototype/tokens.css
  --sidebar-w`) est mis à jour en même temps pour rester la source de
  vérité que `DimensionsTests.LesDimensionsCorrespondentAuCss` vérifie
  déjà — sans cette mise à jour, ce test casse. Découverte au passage :
  `GalerieTokensViewModel.Dimensions` recopie les valeurs de
  `Dimensions.axaml` À LA MAIN (commentaire de tête : "valeurs recopiées
  de Dimensions.axaml") au lieu de les résoudre dynamiquement — tout
  changement de valeur dans `Dimensions.axaml` doit donc être répercuté
  manuellement ici aussi, sans quoi `GalerieTokensTests` casse
  silencieusement. Probablement la même cause de fond que l'échec
  préexistant déjà documenté (`StatCardW`/`SwitchH`), pas creusé plus
  loin ici. 1085/1087 sur toute la suite (même seul échec préexistant).
- **2026-10-15 03:39** (`2ae0028`, branche `main`) — **Zone
  `ViewModels/Views/Controls` touchée, sur demande explicite de
  l'utilisateur**. Signalement de départ : "on ne peut pas réactiver une
  matière" — investigation qui a révélé que ce n'est PAS un bug mais une
  fonctionnalité jamais construite (`IMatiereRepository`/`Matiere`
  domaine/`MatieresController` n'ont aucune méthode de restauration ;
  `EntiteBase.MarquerSupprime()`, partagé par toutes les entités, n'a
  aucune contrepartie inverse nulle part dans le projet). **Reporté sur
  demande de l'utilisateur** ("laisse ça") — proposition déjà écrite si
  le sujet revient : `EntiteBase.Restaurer()` + `RestaurerMatiereCommand`/
  `PUT /api/matieres/{id}/restaurer` + case "Afficher aussi les matières
  archivées" sur l'écran Liste (aujourd'hui, une matière archivée
  disparaît purement et simplement, `EfMatiereRepository.ObtenirToutesAsync`
  filtre `!EstSupprime`).
  Suite donnée à la place : balayage demandé explicitement pour la même
  famille de bug que le correctif Réactiver Élève/Enseignant (fiche qui
  ne se rafraîchit pas après une action). Trouvé : `ClassesFicheViewModel`/
  `MatieresFicheViewModel.ModifierAsync` n'étaient pas cassées (message
  honnête "retournez à la liste", RAPPORT.md §45/§54) mais en retard sur
  le meilleur patron maintenant en place — alignées sur demande explicite
  ("aligne les"). `NomAffiche`/`SalleAffichee`/`CycleAffiche`/
  `EffectifAffiche`/`TitulaireAffiche` (Classes) et `NomAffiche`/`Code`/
  `CodeAffiche`/`Initiales` (Matières) deviennent observables, réappliqués
  après un enregistrement réussi ; le message "retournez à la liste"
  disparaît (devenu inutile). 2 nouveaux tests + 1 test existant mis à
  jour (message de confirmation changé), 1085/1087 sur toute la suite
  (même seul échec préexistant et sans rapport).
- **2026-10-15 03:01** (`5504ca4`, branche `main`) — **Zone
  `ViewModels/Views/Controls` touchée, sur demande explicite de
  l'utilisateur**. Sous-projet 3 ("responsive fenêtre desktop", approche
  pragmatique retenue après discussion) : aucune fenêtre n'avait de
  taille minimale et la sidebar (AppShell, partagée par tous les écrans)
  avait une largeur fixe de 248px sans aucun mécanisme de repli — audit
  des écrans Élève/Enseignant eux-mêmes : déjà proportionnels, rien à
  corriger là, le seul vrai risque structurel était la coquille globale.
  `MainWindow.axaml` : `MinWidth=860`/`MinHeight=700`. `AppShell`/sidebar :
  repli automatique à 72px (jeton `SidebarWCollapsed`, déjà présent dans
  `Dimensions.axaml` mais jamais utilisé) sous 1024px de largeur de
  fenêtre — reprend tel quel un breakpoint déjà défini dans le prototype
  de référence (`PLAN/prototype/design-system.css` §15 "Responsive")
  mais jamais implémenté côté Avalonia. Volontairement PAS le tiroir
  mobile du même prototype (portée tranchée : desktop redimensionné
  seulement, jamais une vraie cible tablette/mobile — les projets
  Android/iOS/Browser de ce client restent des squelettes Avalonia par
  défaut). 4 nouveaux tests, 904/906 sur toute la suite (même seul échec
  préexistant et sans rapport).
  **Incident de branche pendant ce commit, corrigé dans la foulée** : le
  commit original (`2876633`) est parti par erreur sur
  `integration/fusion-2026-09-22` (basculement de branche entre deux
  tours de conversation, cause exacte non identifiée). Rapatrié sur
  `main` par `git cherry-pick`, avec un conflit de fusion résolu dans
  `AppShell.cs`/`MainWindow.axaml` — la cause du conflit : la branche
  d'intégration contient déjà ta palette de recherche globale Ctrl/Cmd+K
  (`OuvrirRechercheCommand`/`RechercheDemandee`, commit `678006d`), pas
  encore fusionnée dans `main` au moment de ce cherry-pick, donc exclue
  de la résolution (rien à voir avec le repli de sidebar). **Le commit
  `2876633` reste tel quel sur ta copie locale d'`integration/fusion-2026-09-22`
  (jamais touchée, jamais resetée)** — cette branche avait de toute façon
  déjà divergé de `origin/integration/fusion-2026-09-22` avant mon
  erreur (tu avais poussé `b4c1555`/`ce3cf9f` depuis une autre session,
  absents de ta copie locale) : à réconcilier toi-même, ce n'est pas lié
  à ce chantier. Une prochaine fusion main→integration verra probablement
  ce commit comme un doublon inoffensif (même contenu, deux SHA
  différents) plutôt qu'un conflit.
- **2026-10-15 02:29** (`2cafd12`, branche `main`) — **Zone
  `ViewModels/Views/Controls` touchée, sur demande explicite de
  l'utilisateur**. Sous-projet 2 ("audit validation", suite du découpage
  discuté après l'entrée précédente) : audit de tous les formulaires
  Élève/Enseignant restants — résultat honnête, presque rien à combler
  (`EnseignantsNouveauViewModel` et les deux modales Modifier sont déjà
  au même niveau de rigueur que ce qui avait déjà été vérifié). Seul écart
  réel trouvé : le dépôt de document enseignant (diplôme/contrat) n'était
  refusé pour taille excessive que côté serveur
  (`[RequestSizeLimit]` 10 Mo sur `DocumentsEnseignantController.Deposer`),
  retombant sur "L'Api a répondu avec une erreur (413)." —
  `ServiceApiBase.LireMessageErreurAsync` n'a aucun message dédié pour un
  413 Kestrel (corps non-JSON). `EnseignantsFicheViewModel.
  DeposerDocumentAsync` vérifie maintenant la taille avant l'envoi, message
  personnalisé nommant le fichier et sa taille. Sweep confirmé (grep
  `RequestSizeLimit` sur tous les contrôleurs) : seul endpoint concerné
  dans tout le projet. 2 nouveaux tests
  (`EnseignantsFicheViewModelDeposerDocumentTests.cs`), 900/902 sur toute
  la suite (même seul échec préexistant et sans rapport). Sous-projet 3
  (responsive, transverse à tout le client) reste à discuter séparément.
- **2026-10-15 02:20** (`bd1a81f`, branche `main`) — **Zone
  `ViewModels/Views/Controls` touchée, sur demande explicite de
  l'utilisateur**. Suite directe de l'entrée précédente (`a0ee57c`) :
  discussion avec l'utilisateur sur la refonte des messages personnalisés/
  validation/responsive des interfaces Élève et Enseignant, découpée en
  sous-projets. Sous-projet 1 : en creusant, le vrai trou n'était pas
  l'absence de toast de succès (la convention déjà établie partout
  ailleurs — modale qui se ferme + écran qui se met à jour visiblement —
  suffit), mais que `EnseignantsFicheViewModel`/`ElevesFicheViewModel.
  ModifierAsync` ignoraient le résultat de la modale "Modifier" et ne
  rafraîchissaient jamais les champs d'identité affichés (Nom/Téléphone/
  Qualification/Spécialité pour Enseignant ; Nom/Date de naissance/Sexe
  pour Élève) — même famille de bug que le correctif Réactiver précédent,
  déjà documentée comme limite connue dans le code avant cette revue.
  Même traitement : propriétés observables + réapplication depuis la
  modale fermée en succès. 2 nouveaux tests
  (`EnseignantsFicheViewModelModifierTests.cs`,
  `ElevesFicheViewModelModifierTests.cs`), 898/900 sur toute la suite
  (même seul échec préexistant et sans rapport qu'à l'entrée précédente).
- **2026-10-15 01:46** (`a0ee57c`, branche `main`) — **Zone
  `ViewModels/Views/Controls` touchée, sur demande explicite de
  l'utilisateur** (bug signalé : "le bouton Réactiver Eleve et Enseignant
  ne fonctionne pas"). Root cause trouvée par l'utilisateur lui-même avant
  même que je ne la confirme en lecture de code : `EnseignantsFicheViewModel`
  et `ElevesFicheViewModel` (écrans "Fiche", PAS les écrans Liste — ceux-là
  étaient déjà corrects) avaient `ActifAffiche`/`StatutAffiche` en
  propriétés `get`-only posées une seule fois au constructeur ;
  `BasculerActifAsync` ignorait le booléen renvoyé par
  `ServiceModal.ConfirmerAsync` et ne les mettait donc jamais à jour après
  un succès — la modale se fermait normalement, mais rien ne changeait à
  l'écran. `ActifAffiche` devient `[ObservableProperty]`, `StatutAffiche`
  un calcul dérivé (`ActifAffiche ? "Actif" : "Inactif"`) — exactement le
  patron déjà en place dans `UtilisateursFicheViewModel` (trouvé après
  coup, confirme que ce n'est pas une invention). 2 nouveaux tests
  (`EnseignantsFicheViewModelBasculerActifTests.cs`,
  `ElevesFicheViewModelBasculerActifTests.cs`), 7/7 sur le filtre
  `BasculerActif`, 896/898 sur toute la suite `GenieSoft.Client.Tests` (le
  seul échec, `GalerieTokensTests.LaGalerieMontreChaqueDimensionDeDimensionsAxaml`,
  est préexistant et sans rapport — jeton de dimension `Dimensions.axaml`
  manquant dans la galerie de design, pas investigué ici).
- **2026-10-12 19:52** (`dde210c`, branche `main`) — RAPPORT.md §90.
  Suite directe de §89 : le client plantait au lancement
  (`PendingModelChangesWarning`) — la migration `AjoutPermissionModifierEcheancier` n'avait été
  générée que côté serveur. `GenieSoft.Client.Data` a son propre historique EF séparé (base SQLite
  locale), à régénérer systématiquement en plus du serveur dès qu'une migration touche une classe
  de configuration partagée (`GenieSoft.Persistence.Commun/Configurations/*`). Migration ajoutée +
  4 assertions de comptage total de migrations mises à jour (10 → 11) dans
  `GenieSoftLocalDbContextMigrationTests.cs`. 7/7 au vert.
- **2026-10-12 18:40** (`75a4ac8`, `d6fc6c2`, branche `main`) — RAPPORT.md §89.
  **Zone `ViewModels/Views/Controls` touchée, sur demande explicite** ("wi sa me va ; et touche la
  zone") : corrige un bug réel signalé ("j'ai vue qu'on pouvait assigner paiement pour un eleve
  plusieur fois jusqu'a depasser la grille tarificataire de la periode") — rien n'empêchait un 2e
  échéancier pour le même élève × type de frais × période, chacun restant payable indépendamment.
  `CreerEcheancierHandler`/`ServiceEcheanciersLocal` refusent désormais le doublon ; nouveau
  `ModifierEcheancierCommand`/`Handler` + `PUT /api/echeanciers/{id}` + permission
  `echeancier.modifier` permettent de corriger un échéancier tant qu'aucun paiement n'a été
  enregistré, même partiel (demande explicite de l'utilisateur). Ajouté dans
  `EnregistrerPaiementViewModel`/`View` — **INLINE, pas une 2e modale** (une première version
  aurait levé `InvalidOperationException`, `ServiceModal` n'autorisant qu'une modale active à la
  fois ; corrigé avant tout test manuel, même piège déjà documenté pour l'archivage de mode de
  paiement dans ce même fichier). 15 nouveaux tests au total (Domain/Application/Client), tous verts.
- **2026-10-12 17:05** (`2636cd3`, `d39a6ce`, branche `main`) — RAPPORT.md §88.
  Root cause + correctif des 3 tests pré-existants cassés signalés en §87 (demande :
  "creuse loin pour qu'on voit" puis "va jusqu'a ecrire les deux etapes") : 4 colonnes/
  tables du modèle EF partagé (`classe.salle`, l'index unique de `statut_enseignant`,
  `enseignant.email`, la table `enseignant_matiere`) ajoutées avant le passage du client
  aux vraies migrations EF (2026-10-02) n'avaient jamais reçu leur étape de rattrapage
  dans `MigrationsLocales.cs` — même trou qu'Etape8/9/10, jamais fait pour ces 4-là.
  Ajout des étapes 11-14 (même mécanisme, aucune zone UI touchée) + 8 tests, 24/24 sur
  `MigrationsLocalesTests`. Les 2 derniers trouvés (`enseignant.email`/`enseignant_matiere`)
  via un balayage des migrations serveur de la même fenêtre, pas seulement les 2 signalés
  initialement. Fichiers `geniesoft-local.db` de test déjà "adoptés" (donc immunisés contre
  tout correctif de ce pont) supprimés dans `GenieSoft.Client.Tests`/`GenieSoft.Client.Data.Tests`
  (régénérés automatiquement) pour confirmer : les 4 tests d'intégration passent désormais.
- **2026-10-12 12:40** (`136da13`, `0eaf50b`, branche `main`) — RAPPORT.md §85.
  Découvert via le dashboard de contrôle : un établissement synchronisé pour de
  vrai (élève ajouté, visible côté serveur) n'affichait pourtant aucun appareil
  ni historique de synchro dans le dashboard — le client desktop n'appelait
  jamais `POST /api/appareils` ni `/api/journaux-synchronisation/*`, pourtant
  déjà exposés côté Api. `Appareil` (domaine) accepte désormais l'id déjà
  généré côté client (`GestionnaireAppareil`) plutôt que d'en générer un
  second ; `CreerAppareilCommand`/`Handler` rendu idempotent (le client
  appelle cet endpoint à chaque cycle, pas qu'une fois).
  `MoteurSynchronisation.SynchroniserAsync` encadre maintenant le push/pull
  existant par l'enregistrement de l'appareil + l'ouverture/fermeture d'un
  journal de synchro — toujours best-effort (jamais bloquant pour le
  push/pull réel, même si le compte n'est pas Administrateur, seul rôle ayant
  ces permissions pour l'instant ; élargir aux autres rôles explicitement
  différé sur demande de l'utilisateur). 193/193 sur
  `GenieSoft.Client.Data.Tests` (189 existants + 4 nouveaux, dont un vrai test
  de bout en bout Postgres/Api), aucune régression. Pas de zone UI touchée
  (`GenieSoft.Client.Data`/`GenieSoft.Application`/`GenieSoft.Api`/
  `GenieSoft.Domain` uniquement, jamais `ViewModels/Views/Controls`).
- **2026-10-12 14:53** (`d52b7c5`, branche `main`) — RAPPORT.md §87.
  **Zone `ViewModels/Views/Controls` touchée, sur demande explicite**
  (comme ci-dessous) : ajout de la création à la volée d'un type de frais/
  d'une période dans Paramètres > Frais de scolarité (jusqu'ici, il fallait
  passer par "Assigner des frais", Finances). Même patron que
  `AssignerFraisViewModel`, dupliqué volontairement. 10/10 sur
  `ParametresFraisViewModelTests`.
  **Découverte collatérale signalée, sans rapport avec ce commit** : 3 tests
  pré-existants échouent déjà sur `main` sans aucune de mes modifications
  (confirmé via `git stash`) — `ElevesListeViewModelOperationsTests` (2 tests
  d'import, `SQLite Error: no such column: c.salle` dans
  `LocalClasseRepository`) et `ServiceStatutsEnseignantsLocalTests`
  (contrainte d'unicité locale qui ne se déclenche plus). Détail complet
  dans RAPPORT.md §87 — probablement un retard des migrations locales
  SQLite sur le modèle EF actuel, pas investigué plus avant.
- **2026-10-12 13:43** (`6b52a6c`, branche `main`) — RAPPORT.md §86.
  **Zone `ViewModels/Views/Controls` touchée, sur demande explicite de
  l'utilisateur** (voir §3 ci-dessus) : cocher "Professionnel" (ou n'importe
  quelle case Cycles/Types d'enseignement) dans Paramètres ne faisait jamais
  réapparaître le module correspondant. Cause : `IsChecked` en TwoWay
  (défaut Avalonia) pose la propriété liée à `true` avant que `Command` ne
  s'exécute — la garde "si déjà actif, ne rien faire" du ViewModel voit donc
  un état déjà actif dès le premier clic et retourne sans jamais appeler le
  repository. Correctif dans `ParametresView.axaml` uniquement
  (`Mode=OneWay` sur les 6 cases) — aucune ligne de ViewModel modifiée, le
  code existant était déjà correct dans son intention. **Pas vérifié
  visuellement** (pas d'affichage disponible ici) : à confirmer sur un poste
  réel avant de considérer ça clos.
- **2026-10-12 00:48** (`d56d89b`, branche `worktree-dashboard-controle`) —
  Correctif découvert en lançant la suite complète avant de proposer la fusion
  (étape de la skill finishing-a-development-branch) : `SynchronisationApiFactory`
  (`src/GenieSoft.Client/GenieSoft.Client.Data.Tests/`), un doublon volontaire et
  préexistant de `GenieSoftApiFactory`, n'avait pas reçu le même relèvement de la
  limite de débit d'amorçage (durcissement de la tâche 2 de ce chantier) — elle
  appelle `/api/amorcage/etablissement` ~29 fois (une fois par test) dans une
  seule fenêtre partagée par toute la collection `"Synchronisation"`, ce qui
  cassait 23 tests préexistants et sans rapport avec ce chantier
  (`SynchronisationBoutEnBoutTests`, 429 Too Many Requests). Même correctif que
  `GenieSoftApiFactory` (limite 1000/10min en test). 23 échecs -> 0 après
  correctif (189/189). Fichier de test d'infrastructure uniquement, aucune
  logique métier ni UI touchée (pas dans `ViewModels/`, `Views/`, `Controls/`).
- **2026-10-11 23:26** (`f68a4fa`, `4982c11`, `e9b5932`, `e3b3b6e`, `dd1a858`,
  branche `worktree-dashboard-controle`) — Vague de correctifs unique suite à
  une revue finale de l'ensemble de la branche (après que les 6 tâches du plan
  aient chacune déjà passé leur propre revue scoped-tâche) : 6 "Important" +
  plusieurs "Mineur" triés, 6 corrigés dans cette vague (Fix A-F), 3 explicitement
  reportés (grants colonne, `REVOKE CREATE ON SCHEMA public FROM PUBLIC`
  global, tests additionnels au-delà de ce qui est spécifié).
  - `f68a4fa` (Fix A + D + F1) : la vue `dashboard_nombre_eleves` et les 3
    requêtes brutes de `ServiceLectureDashboard` ne filtraient pas
    `est_supprime` — un élève soft-supprimé était compté comme actif/facturable
    ; un établissement/appareil soft-supprimé restait visible. Le rôle
    `dashboard_lecture` est désormais créé en **NOLOGIN, sans mot de passe**
    (au lieu d'un mot de passe placeholder committé en clair) — une étape
    manuelle (`ALTER ROLE ... LOGIN`) devient strictement nécessaire pour qu'il
    puisse même se connecter. Écart documenté : Postgres rejette un paramètre
    bindé dans la clause `PASSWORD` de `ALTER ROLE` (confirmé par une vraie
    erreur `42601`) — les fixtures de test utilisent `quote_literal()` côté
    Postgres plutôt qu'un échappement manuel en C#. `ServiceLectureDashboard`
    constructeur : `IsNullOrWhiteSpace` remplace un `??` qui ne déclenchait
    jamais sur la config réelle (`""`, pas `null`).
  - `4982c11` (Fix B) : limite de débit d'amorçage partitionnée par IP
    (`AddPolicy`/`RateLimitPartition`) au lieu d'un `AddFixedWindowLimiter`
    global qui pouvait bloquer l'opérateur légitime à cause d'une seule IP
    attaquante ; log d'alerte ajouté sur le chemin clé-invalide (adresse IP
    seulement, jamais la clé tentée).
  - `e9b5932` (Fix C + F3) : limite de débit (10/min, même schéma partitionné)
    sur `/Connexion` elle-même (aucune protection brute-force n'existait) ;
    cookie d'authentification durci (`SecurePolicy.Always`, `SameSite.Strict`)
    + `UseHsts()` hors Development.
  - `e3b3b6e` (Fix F2) : `NouvelEtablissementModel.OnPostAsync` catchait
    uniquement `HttpRequestException` — timeout ou JSON malformé remontaient en
    500 brut ; second catch générique ajouté.
  - `dd1a858` (Fix E, doc seule) : guide de déploiement étendu de 3 à 9 étapes
    (rotation de clé des deux côtés, HTTPS/TLS obligatoires, allowlist IP,
    jamais `Development` en prod, Postgres 15+, clarification que
    l'alerting email n'existe pas encore — V1.1).

  Tests (chacun lancé une seule fois après le vert, comme d'habitude) :
  `DashboardLectureRoleTests` 4/4, `ServiceLectureDashboardTests` +
  `ServiceRelaisAmorcageTests` 4/4, `AmorcageLimitationDebitTests` +
  `AuthControllerTests` 4/4 (aucune régression du partitionnement par IP),
  `ConnexionTests` 3/3 (aucune régression du cookie `SecurePolicy.Always`
  contre `WebApplicationFactory`). Rapport complet :
  `.superpowers/sdd/2026-10-11-dashboard-controle/fix-wave-final-review-report.md`.
  Le conteneur Postgres de dev partagé (`geniesoft-postgres-dev`) n'a
  volontairement PAS été retouché — sa vue `dashboard_nombre_eleves` déjà
  appliquée reste désynchronisée de la migration (coût documenté, accepté par
  le contrôleur, d'avoir corrigé une migration pas encore fusionnée).
- **2026-10-11 22:55** (commits `58aa1d2`..`b6923d4` et cette entrée, branche `worktree-dashboard-controle`) —
  Nouveau sous-projet séparé `dashboard-controle/` (hors de `GenieSoft.slnx`, hébergement prévu sur un
  compte/réseau différent de l'API) : dashboard de monitoring (établissements,
  appareils, historique de synchro, nombre d'élèves actifs pour la facturation) +
  formulaire de création d'établissement qui relaie vers `POST /api/amorcage/
  etablissement`. Spec complète : `docs/superpowers/specs/
  2026-10-11-dashboard-controle-design.md`.

  Isolation de sécurité centrale : un rôle Postgres dédié `dashboard_lecture`
  (migration `AjoutRoleEtVueDashboardLecture`, `src/GenieSoft.Infrastructure/
  Persistence/Migrations/`) n'a JAMAIS de droit sur une table métier (eleve,
  paiement, utilisateur...) — seulement `SELECT` sur `etablissement`/`appareil`/
  `journal_synchronisation` et sur une vue agrégée `dashboard_nombre_eleves`
  (jamais la table `eleve` elle-même). Le dashboard n'a donc, par défaut, aucun
  accès à l'API applicative — sauf la SEULE écriture nécessaire (création
  d'établissement), un relais serveur à serveur délibéré et assumé vers
  l'endpoint d'amorçage existant, durci pour l'occasion (limite de débit 5/10 min
  par défaut, log d'alerte à chaque création réussie — `AmorcageController.cs`).

  **Étapes manuelles obligatoires avant mise en production (jamais automatisées,
  jamais commitées)** — liste canonique tenue à jour dans `RAPPORT.md` §84, reprise
  ici en entier pour que tu n'aies pas à sauter d'un fichier à l'autre ; en cas de
  divergence entre les deux copies, `RAPPORT.md` fait foi :
  1. `ALTER ROLE dashboard_lecture WITH LOGIN PASSWORD '<secret réel>';`
     directement sur la base de production. Depuis le correctif de sécurité du
     2026-10-11 (revue finale de branche, Fix D), la migration crée désormais ce
     rôle en **NOLOGIN, sans aucun mot de passe** — cette étape n'est donc plus
     seulement recommandée, elle est **strictement nécessaire** pour que le rôle
     puisse même se connecter (avant ce correctif, un mot de passe placeholder
     committé dans la migration restait valide par défaut si on oubliait cette
     étape — c'était le trou de sécurité corrigé).
  2. Clé `X-Cle-Amorcage` dédiée au dashboard, DES DEUX CÔTÉS — pas un seul :
     générer une clé DÉDIÉE (jamais réutiliser la clé de développement/tests) et
     la configurer (a) côté dashboard : `ApiAmorcage:CleSecrete` ; (b) côté Api,
     dans SON PROPRE environnement d'hébergement : `Amorcage:CleSecrete`. Les
     deux valeurs doivent être identiques, et l'ancienne clé dev/curl-era doit
     arrêter d'être valide en production.
  3. `ApiAmorcage:UrlBase` (dashboard) doit être en `https://` en production,
     JAMAIS `http://` — la valeur de dev (`http://localhost:5139`) est réservée
     au développement local uniquement ; envoyer `X-Cle-Amorcage` en clair sur un
     vrai réseau la ferait fuiter.
  4. `ConnexionLectureBaseDeDonnees` (dashboard) doit utiliser `SSL Mode=Require`
     en production (`VerifyFull` pour une garantie plus forte) — cette connexion
     traverse des comptes/réseaux différents par conception, jamais en clair.
  5. Allowlist IP (défense en profondeur, déjà recommandée par la spec) : si
     l'hébergement Postgres le permet, restreindre les IP autorisées à se
     connecter en tant que `dashboard_lecture` au seul réseau d'hébergement du
     dashboard.
  6. Configurer `ConnexionLectureBaseDeDonnees` (dashboard) avec les identifiants
     `dashboard_lecture` réels (mot de passe posé à l'étape 1), et
     `CompteAdmin:NomUtilisateur`/`CompteAdmin:MotDePasseHache` (généré via
     `dotnet run --project dashboard-controle/DashboardControle.Web --
     hacher-mot-de-passe <motdepasse>`) — toujours via variables d'environnement
     de l'hébergement du dashboard, jamais dans un fichier commité.
  7. Ne JAMAIS lancer le dashboard avec `ASPNETCORE_ENVIRONMENT=Development` en
     production — `appsettings.Development.json`, committé, contient un hash de
     mot de passe opérateur de dev et une clé d'amorçage de dev fonctionnels ; le
     mode Development ne doit jamais être actif hors développement local.
  8. Confirmer que la version de Postgres en production est 15 ou ultérieure
     avant de s'appuyer sur les privilèges restreints de ce rôle — avant
     Postgres 15, le pseudo-rôle `PUBLIC` (donc tout rôle, y compris
     `dashboard_lecture`) a par défaut `CREATE` sur le schéma `public`. Les
     tests et le dev local de ce projet utilisent déjà Postgres 16.
  9. Alerting — ce qui existe VRAIMENT aujourd'hui, pour ne pas se tromper : la
     spec de conception (section « Durcissement du canal 2 ») demande un « log
     structuré + notification, email par exemple » à chaque amorçage réussi.
     Seul le log structuré (`LogWarning`, visible dans les logs de l'Api) a été
     construit dans cette V1 — **aucun canal email/notification n'existe**. Ne
     pas supposer qu'une alerte email est câblée ; travail explicitement différé
     à une V1.1 future (pas oublié, juste pas fait).
  10. Limiteurs de débit (Api `amorcage` et dashboard `/Connexion`, ajoutés lors
      de la revue finale de branche, 2026-10-11) partitionnés par
      `HttpContext.Connection.RemoteIpAddress` : si déployé un jour derrière un
      proxy inverse/équilibreur de charge, cette adresse deviendra celle du
      proxy pour toutes les requêtes et les limiteurs redeviendront
      effectivement globaux. Configurer `ForwardedHeadersOptions`/
      `UseForwardedHeaders()` avant d'introduire un tel proxy — aucune
      topologie de ce genre n'existe dans ce dépôt aujourd'hui, pas bloquant
      pour l'instant.

  Tests : `Infrastructure.Tests` (`DashboardLectureRoleTests`, vrai Postgres) 3/3
  — dont la preuve concrète que `dashboard_lecture` ne peut ni lire `eleve`
  directement ni écrire sur `etablissement` ; `Api.Tests`
  (`AmorcageLimitationDebitTests`, fabrique dédiée à limite basse, sans affecter
  les 25 appels d'amorçage déjà existants dans la collection `"Api"`) 1/1 ;
  `DashboardControle.Web.Tests` (`ConnexionTests`, `ServiceLectureDashboardTests`,
  `ServiceRelaisAmorcageTests`) — authentification par cookie, lecture via le
  rôle restreint contre un vrai schéma GenieSoft migré, relais HTTP mocké.

  **Hors périmètre de cette V1, sur demande explicite seulement** : total des
  paiements/revenus, accès des admins d'établissement au dashboard,
  suspension/réactivation d'un établissement, réplique Postgres dédiée, 2FA sur
  le compte opérateur (recommandée, pas bloquante).
- **2026-10-11 22:42** (`feb8d50`, branche `worktree-dashboard-controle`) —
  Dashboard de contrôle, tâche 5 : la SEULE écriture autorisée depuis ce
  dashboard séparé vers l'Api GenieSoft — relais serveur à serveur
  `ServiceRelaisAmorcage` vers `POST /api/amorcage/etablissement` (durci à
  la tâche 2), avec l'en-tête `X-Cle-Amorcage` (secret dédié,
  `ApiAmorcage:CleSecrete`, nouvelle section de config). Nouvelle page
  `/NouvelEtablissement` (formulaire), reliée depuis `/Index`. Validation
  dupliquée dans `NouvelEtablissementModel.OnPostAsync` (volontairement —
  ce projet n'a toujours aucune référence à `GenieSoft.*`) : vérifiée
  champ par champ contre le vrai `AmorcerEtablissementValidator`
  (`src/GenieSoft.Application/Amorcage/Commands/AmorcerEtablissement/
  AmorcerEtablissementValidator.cs`) avant transcription — correspondait
  exactement, aucune dérive trouvée. `Secteur` envoyé en `int` (0=Public,
  1=Privé) plutôt que l'enum `GenieSoft.Domain.Enums.Secteur` (même
  raison de décorrélation) : confirmé par lecture que
  `src/GenieSoft.Api/Program.cs` n'enregistre aucun
  `JsonStringEnumConverter` (grep vide), donc la sérialisation par défaut
  de l'enum est déjà un entier — identique au contrat `int` envoyé ici.
  Les noms de propriétés du record `CommandeNouvelEtablissement` et du
  contrat JSON de l'API (`AmorcerEtablissementCommand.cs`,
  `AmorcageController.cs`) vérifiés identiques un par un. TDD :
  `ServiceRelaisAmorcageTests` d'abord rouge en échec de compilation réel
  (4 types introuvables : `ResultatNouvelEtablissement`,
  `OptionsApiAmorcage`, `ServiceRelaisAmorcage`,
  `CommandeNouvelEtablissement`), puis vert (1/1) après implémentation
  avec `Moq`/`Moq.Protected` sur un `HttpMessageHandler` mocké. Suite
  filtrée finale (`ServiceRelaisAmorcageTests` + `ConnexionTests` de la
  tâche 3, un seul run combiné) : 4/4 au vert, aucune régression —
  l'enregistrement DI de `AddHttpClient<ServiceRelaisAmorcage>()` ne
  perturbe pas la résolution des tests de connexion. Vérifié aussi
  manuellement en conditions réelles de bout en bout : vraie Api
  GenieSoft lancée en local (port 5139, environnement Development, clé
  de dev `cle-amorcage-developpement-uniquement` — déjà identique entre
  `appsettings.Development.json` de l'Api et du dashboard, aucune
  réconciliation nécessaire) + vrai dashboard lancé (port 5280) + vraie
  connexion par cookie + vrai POST du formulaire `/NouvelEtablissement`
  (`Secteur=1`) relayé jusqu'à l'Api réelle : GUID d'établissement retourné
  (`08a36046-…`), confirmé créé dans Postgres (`secteur` stocké = `Prive`,
  cohérent avec l'entier `1` envoyé) et visible sur `/Index` avec
  "Oui" / 0 / 0 juste après. Deux lignes de test (celle-ci + un établissement
  de contrôle créé par curl direct pour valider l'Api seule avant de passer
  par le dashboard) retirées de Postgres juste après (établissement +
  utilisateur + utilisateur_role + changement_serveur associés, dans
  l'ordre des contraintes de clé étrangère) — base de dev revenue
  exactement à son état d'avant («École de test», 501/501, seule ligne
  restante). Vérifié que `ServiceRelaisAmorcage` n'appelle bien qu'un seul
  endpoint (grep sur le fichier : une seule construction de
  `HttpRequestMessage`, un seul `SendAsync`), conformément à la contrainte
  « aucun autre appel que celui-ci depuis ce dashboard ». UI du
  dashboard-controle, projet séparé — pas la zone `ViewModels`/`Views`/
  `Controls` du client GenieSoft.
- **2026-10-11 22:03** (`5524213`, branche `worktree-dashboard-controle`) —
  Dashboard de contrôle, tâche 4 : lecture réelle (lecture seule) des
  établissements, appareils, historique de synchro et comptage d'élèves,
  directement depuis Postgres via le rôle restreint `dashboard_lecture`
  (Tâche 1) — jamais via l'API GenieSoft. Nouveau `ServiceLectureDashboard`
  (`Npgsql` brut, pas d'EF) avec 3 requêtes : `etablissement` LEFT JOIN vue
  `dashboard_nombre_eleves`, `appareil`, `journal_synchronisation`. `/Index`
  affiche désormais la vraie table des établissements (nom/actif/élèves
  actifs/total) ; nouvelle page `/Etablissement/{id}` affiche ses appareils
  et son historique de synchro. TDD : test d'intégration
  `ServiceLectureDashboardTests` (2 cas) d'abord rouge en échec de
  compilation réel (`ServiceLectureDashboard` introuvable — vérifié en
  retirant temporairement le service et son câblage DI via un commit WIP
  mis de côté puis restauré, pas juste supposé), contre un vrai conteneur
  Postgres jetable (Testcontainers) avec les VRAIES migrations GenieSoft
  (dont celle du rôle/vue de la Tâche 1) et des entités domaine réelles
  (`Etablissement`/`StatutEleve`/`Eleve`/`Appareil`, signatures vérifiées
  contre `src/GenieSoft.Domain/Entities/` avant transcription — toutes
  correspondaient exactement au brief), puis vert (2/2). Seule référence de
  TEST à `GenieSoft.Infrastructure` (`DashboardControle.Web.Tests.csproj`) —
  vérifié par grep que `DashboardControle.Web.csproj`/son code source et son
  `bin/` de build restent à zéro référence/DLL `GenieSoft.*`, l'isolation
  runtime voulue par la spec tient toujours. Suite `ConnexionTests` de la
  Tâche 3 re-vérifiée (3/3, inchangée — l'ajout conditionnel du brief pour
  `ConnexionLectureBaseDeDonnees` dans `DashboardFactory` n'a pas été
  nécessaire, ces tests n'atteignent jamais `/Index` avec une session
  valide). Vérifié aussi manuellement en conditions réelles (`docker start`
  + migrations EF appliquées + `dotnet run` + `curl`, pas de navigateur
  disponible) contre le vrai Postgres de dev (port 5433, établissement
  "École de test" existant, 501 élèves actifs, + un appareil/une synchro
  insérés puis retirés juste pour la vérification) : `/Index` affiche
  "École de test" / Oui / 501 / 501 avec le lien vers `/Etablissement/{id}`,
  qui affiche à son tour l'appareil et l'historique de synchro insérés avec
  les bonnes valeurs. UI du dashboard-controle, projet séparé — pas la zone
  `ViewModels`/`Views`/`Controls` du client GenieSoft.
- **2026-10-11 20:28** (`72ceb67`, branche `worktree-dashboard-controle`) —
  Dashboard de contrôle, tâche 3 : fondation du nouveau sous-projet .NET
  séparé `dashboard-controle/` (racine du dépôt, sibling de `src/`/`tests/`),
  solution propre `DashboardControle.slnx` jamais fusionnée dans
  `GenieSoft.slnx`, zéro référence à `src/GenieSoft.*` (vérifié par grep sur
  les `.csproj` et sur tout le dossier — isolation runtime totale voulue par
  la spec). `DashboardControle.Web` : Razor Pages, auth par cookie (politique
  de secours = tout protégé par défaut, seule `/Connexion` porte
  `[AllowAnonymous]`), une seule page protégée pour l'instant (`/Index`) ;
  les tâches 4 et 5 y ajouteront du contenu sans changer ce mécanisme. Hash
  de mot de passe dev généré via l'outil intégré (`dotnet run --
  hacher-mot-de-passe DevPassword123!`) et collé dans
  `appsettings.Development.json` (`operateur` / `DevPassword123!`, valeur de
  dev clairement documentée, pas un secret réel). `DashboardControle.Web.Tests`
  (xUnit + `WebApplicationFactory`) : suite filtrée `ConnexionTests` 3/3 au
  vert, lancée une seule fois. Vérifié aussi manuellement en conditions
  réelles (`dotnet run` + `curl`, pas de navigateur disponible) :
  redirection `/Index` → `/Connexion` sans session, "Identifiants invalides"
  sur mauvais mot de passe, cookie de session posé et page "Dashboard de
  contrôle — Connecté." atteinte avec `operateur`/`DevPassword123!`. UI du
  nouveau `dashboard-controle` (projet séparé, pages Razor propres à ce
  sous-projet), pas la zone `ViewModels`/`Views`/`Controls` du client
  GenieSoft.
- **2026-10-11 19:32** (`17f63c1`, branche `worktree-dashboard-controle`) —
  Dashboard de contrôle, tâche 2 : durcissement de `POST
  /api/amorcage/etablissement` (seule écriture possible depuis le futur
  dashboard). Limitation de débit (politique nommée "amorcage", 5
  requêtes/10 min par défaut, `LimitationDebit:Amorcage:PermitLimit`/
  `FenetreMinutes`, renvoie 429) + log d'alerte (`LogWarning`) à chaque
  amorçage réussi. `GenieSoftApiFactory` (25 appels existants, 23
  fichiers, collection "Api" partagée) reçoit une limite haute (1000)
  pour ne pas être affectée ; une fabrique/collection séparée
  (`AmorcageLimitationDebitFactory`/"AmorcageLimitationDebit", limite
  basse = 3) prouve que le 429 se déclenche réellement. TDD : test
  dédié d'abord rouge (429 attendu, 200 obtenu — pas de limiteur),
  puis rouge une seconde fois après câblage du limiteur (503 obtenu —
  le middleware ASP.NET Core rejette par défaut avec 503, pas 429),
  corrigé en fixant `RejectionStatusCode` explicitement, puis vert.
  Suite filtrée (24 classes touchant l'amorçage, dont la nouvelle)
  77/77, lancée une seule fois. Pas de zone UI touchée.
- **2026-10-11 19:06** (`7f5b7c9`, branche `worktree-dashboard-controle`) —
  Correctif suite à la revue de la tâche 1 ci-dessous : le `Down()` de la
  migration `AjoutRoleEtVueDashboardLecture` ne révoquait pas `CONNECT`
  (base) ni `USAGE` (schéma `public`) avant `DROP ROLE`, qui aurait donc
  échoué (Postgres refuse de supprimer un rôle qui détient encore des
  privilèges). Ajout des deux `REVOKE` correspondants. Up() inchangé ;
  suite filtrée re-lancée une fois, toujours 3/3. Pas de zone UI touchée.
- **2026-10-11 18:58** (`58aa1d2`, branche `worktree-dashboard-controle`) —
  Dashboard de contrôle, tâche 1 : rôle Postgres `dashboard_lecture`
  (lecture seule, sans accès à la table `eleve`) et vue
  `dashboard_nombre_eleves`, via une migration EF écrite à la main
  (`AjoutRoleEtVueDashboardLecture`). Mot de passe de rôle encore en
  placeholder, à changer avant production. 3 tests d'isolation
  (`DashboardLectureRoleTests`). Pas de zone UI touchée.
- **2026-10-11** (`808882c` puis correction après revue, branche
  `fix-horodatage-sync-ecrase-paiements`, base `integration/fusion-2026-09-22`
  @ `7bfbcf5`) — Bug signalé par l'utilisateur (Finances) : un paiement
  enregistré (reçu émis) disparaissait silencieusement après synchronisation,
  l'élève repassait "doit encore payer". Diagnostiqué sur les vraies données
  du poste (lecture seule) : 2 échéanciers avec `MontantPaye` stocké
  incohérent avec la somme réelle de leurs paiements. Cause racine, partagée
  serveur/client (RAPPORT.md §83 pour le détail complet) :
  `HorodatageChampsInterceptor` réhorodatait sans condition tout champ d'une
  entité matérialisée par `FusionChampsHelper` lors de l'application d'un
  changement de synchronisation, avec l'heure de TRAITEMENT (serveur ou
  client) plutôt que l'horodatage réel de l'émetteur — un horodatage
  artificiellement récent pouvait alors faire gagner à tort une donnée
  ancienne (ex. une création pas encore à jour) sur une vraie modification
  plus récente en réalité (ex. un paiement), sans qu'aucun conflit ne soit
  détecté. **Revue indépendante avant fusion** : la première version du
  correctif (drapeau booléen global `ApplicationDistanteEnCours`) a été jugée
  trop large — elle suspendait aussi l'horodatage d'un `JournalAudit` ajouté
  en effet de bord dans la même sauvegarde (un paiement poussé audité),
  vérifié vide en pratique contre un vrai Postgres par le relecteur. Corrigé
  en remplaçant le drapeau par un ensemble précis d'entités
  (`IContexteSynchronisable.EntitesSynchroniseesEnCours`, `ISet<EntiteBase>`,
  étendu à `IUnitOfWork`) : seule l'entité que `FusionChampsHelper` vient de
  traiter est exemptée, jamais toute la sauvegarde. Vérifié rouge/vert
  explicitement (test de reproduction confirmé échouant sans le correctif,
  réussissant avec), et la régression trouvée par la revue est désormais
  couverte par 2 tests dédiés. Tests (après correction) : `Persistence.Commun.Tests`
  6/6, `Application.Tests` (Synchronisation) 36/36, `Infrastructure.Tests`
  (`PousserChangementsHandlerJournalisationTests`, vrai Postgres) 4/4,
  `Client.Data.Tests` (e2e Testcontainers) 41/41 — aucune régression. Une
  deuxième revue indépendante (post-correction) a approuvé sans réserve ; 4
  durcissements optionnels relevés (ReferenceEqualityComparer explicite,
  finally englobant côté client contre une annulation, 2 tests renforcés)
  appliqués et re-vérifiés, même résultat 6/6 + 36/36 + 4/4 + 41/41 (détail à
  jour dans RAPPORT.md §83). **Reste à faire, sur demande explicite
  seulement** : réparer les 2 échéanciers déjà corrompus (recalculer
  `MontantPaye`/`Solde` à partir des vrais paiements, des deux côtés) — ce
  correctif empêche la récurrence, ne répare pas les données déjà touchées.

- **2026-10-10** (`4191511`, branche `message-sync-session-expiree`,
  base `integration/fusion-2026-09-22` @ `8c59228`) — Bug signalé par
  l'utilisateur : « la synchronisation a un problème », message
  « Synchronisation impossible — vérifiez votre connexion ». Diagnostiqué en
  reproduisant le même appel que le bouton depuis ce poste : le serveur
  distant répondait parfaitement (vérifié par requêtes HTTP directes), la
  vraie cause était la session locale expirée depuis plus de 24h (pas de
  reconnexion en ligne depuis). `ExecuterUnCycleAsync` détectait déjà ce cas
  mais ne posait aucun message, et `AppShell` n'avait jamais lu
  `ServiceSynchronisationArrierePlan.DerniereErreur` (même pour un vrai échec
  réseau) — toujours le même texte générique, trompeur ici. Corrigé : message
  précis posé pour ce cas (`DerniereErreurEstSessionExpiree`), lu en priorité
  par `AppShell`, plus un bouton "Se reconnecter" dans le Flyout de synchro
  (même nettoyage que "Se déconnecter", sans confirmation). Vérifié de bout
  en bout sur ce poste contre la vraie session expirée (DLL temporaires,
  restaurées après, aucune donnée réelle touchée) — détail complet dans
  RAPPORT.md §82, à la demande explicite de l'utilisateur cette fois.
  **Revue indépendante approuvée** avec une correction factuelle (base de
  test et base réelle sont deux fichiers distincts, pas une seule base
  partagée comme écrit initialement — RAPPORT.md §82 mis à jour) et une
  limite connue notée pour un futur lot (seul le clic manuel lit le nouveau
  message, pas encore la boucle automatique).
  `Client.Tests` : 15/15.

- **2026-10-10** (`c3d736d` + `b139324`, branche `stages-pro-et-plafond-grille`,
  base `integration/fusion-2026-09-22` @ `b6f7099`) — Pas des bugs signalés,
  deux avis de l'utilisateur après relecture de l'app en conversation :
  - **Sidebar "Stages"** : restait toujours visible même pour un
    établissement 100% général (choix délibéré depuis 2026-09-21, avec état
    vide), antérieur à l'introduction de la config explicite des types
    d'enseignement actifs. `AppShell.MasquerStagesSiProfessionnelInactifAsync()`
    la retire désormais si "Professionnel" n'est pas activé — même politique
    tolérante que `ChargerBadgeFinancesAsync` (jamais bloquant). **Un
    premier test réel (DI + vraie base locale) a été ajouté puis retiré**
    (`15210ba`, le même jour) : il échouait de façon intermittente en suite
    plus large — `AppShellSyncFlyoutTests.cs` n'a aucun attribut
    `[Collection]`, donc ses propres instances `AppShell` peuvent lire
    `ConfigurationClient.Actuelle` en parallèle, malgré l'appartenance de
    mon test à "État applicatif statique séquentiel" (qui ne protège que
    contre les AUTRES tests de cette collection). Même classe de contention
    déjà documentée dans `EtatApplicatifStatiqueCollection.cs`. La logique
    elle-même n'est pas revenue en arrière, seule sa couverture automatisée
    — retombe sur le même précédent déjà accepté pour
    `ChargerBadgeFinancesAsync`/`ChargerCompteursAsync` (aucun test non
    plus sur leur chemin asynchrone, pour la même raison structurelle).
  - **Plafond grille tarifaire** : on pouvait assigner (et donc faire payer)
    un montant supérieur à la grille tarifaire de référence pour une
    combinaison type × période × classe, sans aucune trace — une réduction
    tracée existe pour descendre sous le tarif, rien d'équivalent pour le
    dépasser. `AssignerFraisViewModel` résout désormais toujours la
    référence de la grille (même après une saisie manuelle, qui n'arrête
    que le pré-remplissage automatique) et affiche un avertissement non
    bloquant (`AvertissementMontantSuperieurGrille`) quand `Montant` la
    dépasse.
  `Client.Tests` : 26/26 (AssignerFraisViewModelTests) + 9/9 (AppShell*, sans
  le test retiré).

- **2026-10-01** (`2cac87d`, branche `garde-fou-assigner-frais-sans-inscription`,
  base `integration/fusion-2026-09-22` @ `8d754f5`) — Pas un bug signalé,
  une question de l'utilisateur après avoir remarqué qu'on peut assigner des
  frais ou enregistrer un paiement à un élève jamais inscrit dans aucune
  classe : « est-ce que c'est une bonne chose ? ». Vérifié dans le code
  (`CreerEcheancierHandler`, serveur) : confirmé, aucune vérification
  d'inscription, délibérément — un échéancier reste légitime sans
  inscription (acompte de préinscription, solde d'une année précédente), un
  blocage serait trop rigide. Décision (avec l'utilisateur) : garde-fou non
  bloquant plutôt que validation stricte. `AssignerFraisViewModel` reçoit la
  liste des inscriptions déjà chargée par `FinancesViewModel` (aucun appel
  réseau de plus) et affiche un `Banner` "warn" (même idiome que le "Cet
  élève n'a aucun frais assigné" d'`EnregistrerPaiementViewModel`) quand
  l'élève choisi n'a aucune inscription — jamais bloquant pour
  `AssignerCommand`. `EnregistrerPaiementViewModel` n'a pas eu besoin du
  même traitement : il exige déjà un échéancier au solde non nul, donc le
  seul chemin réel vers "payer sans inscription" passe par un échéancier
  créé sans inscription en premier lieu — exactement le point couvert ici.
  `Client.Tests` : 15/15.

- **2026-10-01** (`9c01590`/`6d32fe6`, branche `fix-colonnes-manquantes-migration`,
  base `integration/fusion-2026-09-22` @ `040d11c`, **PAS `main`** — SUPERSEDÉ,
  voir note de fusion ci-dessous) — Bug signalé par l'utilisateur : « je ne
  vois plus aucun élève », liste vide sans aucun message d'erreur.
  Diagnostiqué directement sur son poste réel (accès disque direct) :
  `LocalEleveRepository.ObtenirTousAsync` levait `SqliteException` (« no
  such column: e.etablissement_precedent »), jamais interceptée par
  `ElevesListeViewModel` (seuls `AppelApiEchoueException`/
  `HttpRequestException`/`TaskCanceledException` le sont) ni observée par
  le `_ = ChargerElevesAsync()` fire-and-forget du constructeur — d'où
  l'absence totale de message. Cause racine : `eleve.lieu_naissance`,
  `eleve.etablissement_precedent`, `eleve.photo_nom_fichier` (rejoints par
  `b16ce60`) et `statut_eleve.compte_comme_actif` (RAPPORT.md §39) ont
  rejoint le modèle EF sans qu'aucune étape de `MigrationsLocales` ne les
  ajoute aux bases SQLite locales déjà créées avant — `EnsureCreated()` ne
  modifie jamais un fichier existant. Balayage programmatique (pas un grep)
  de TOUTES les colonnes du modèle EF contre le schéma SQLite réel du poste :
  4 colonnes manquantes trouvées sur 2 tables, toutes couvertes par une
  nouvelle `Etape8`. Vérifié de bout en bout sur une copie jetable de la
  vraie base locale du poste : 101 élèves chargés sans exception après
  migration (contre l'exception avant). **Important : ce bug vient de
  `b16ce60`, qui n'est pas encore un ancêtre de `main`** — j'ai donc basé ce
  correctif sur `integration/fusion-2026-09-22`, pas sur `main` comme
  d'habitude. `Client.Data.Tests` : 18/18 (16 existants + 2 nouveaux pour
  `Etape8`).

  **Note de fusion (même jour, commit de fusion `8d754f5`) :** au moment de
  pousser ce correctif sur `integration/fusion-2026-09-22`, le collègue
  (Saino, avec Claude) avait déjà poussé une correction du **même bug**,
  trouvée indépendamment (`032dbb1`, RAPPORT.md §39.8-39.9) — conflit de
  fusion sur `MigrationsLocales.cs`/`MigrationsLocalesTests.cs`, les deux
  ajoutant une `Etape8` pour les mêmes 4 colonnes. Sa version est un
  sur-ensemble strict de la mienne : elle rattrape EN PLUS un index unique
  `(etablissement_id, code)` manquant sur `statut_eleve` que mon balayage
  (colonnes seulement, pas les index) n'avait pas détecté, avec une
  tolérance aux doublons déjà présents sur une base ancienne. Résolu en
  prenant intégralement sa version (`git checkout --theirs` sur les deux
  fichiers) — mes commits restent dans l'historique mais leur contenu texte
  est remplacé par celui du collègue dans le résultat final. 18/18 toujours
  après résolution.

- **2026-10-01** (`2967c3f`, branche `worktree-fix-doublon-grille-tarifaire`,
  base `main` @ `4406f56`) — **Suite directe de la nouvelle consigne de
  l'utilisateur** : « après un bug corrigé, balayer tout le projet pour la
  même classe de bug ». Appliqué juste après le correctif des coefficients
  (`521d4e2` ci-dessous) : `grep` sur toutes les méthodes client qui lèvent
  `DomainException`, croisé avec leurs ViewModels appelants. Trouvé le même
  trou, deux fois, dans le même domaine (Paramètres > Frais de scolarité) :
  `ParametresFraisViewModel.AjouterGrilleTarifaireAsync` (doublon de grille
  tarifaire) et `ModifierGrilleTarifaireViewModel.EnregistrerAsync` (grille
  introuvable). Vérifié que le chemin "Archiver" (`ConfirmationViewModel`,
  utilisé par toutes les confirmations de l'app) a déjà un `catch
  (Exception ex)` générique — aucun trou là. Même correctif que les
  coefficients (`catch (DomainException ex)` ajouté). 4 tests
  nouveaux/étendus, dont un nouveau fichier pour une modale qui n'avait
  aucune couverture. Suite complète : 1 seul échec, un test de performance
  déjà documenté comme flaky par le collègue (RAPPORT.md §38), sans
  rapport avec ce correctif.

- **2026-10-01** (`521d4e2`, branche `worktree-fix-doublon-coefficient-matiere`,
  base `main` @ `8738b0f`) — Bug signalé par l'utilisateur : depuis la fiche
  matière, assigner un coefficient pour une combinaison matière+niveau+année
  déjà configurée faisait planter l'app au lieu d'afficher un message.
  Diagnostic en plusieurs étapes (le premier réflexe — « pas de contrainte
  unique » — était faux, elle existe bien des deux côtés,
  `CoefficientMatiereConfiguration` partagée serveur/local) : la vraie
  cause est que `ServiceCoefficientsMatiereLocal` (SQLite locale) ne
  traduisait jamais la `DbUpdateException`/`SqliteException` brute en
  message humain, et que `MatieresFicheViewModel` ne savait attraper que
  les erreurs HTTP (jamais mis à jour depuis le passage de cet écran au
  repository local). Corrigé en reproduisant le patron déjà établi pour
  les grilles tarifaires (`ServiceGrillesTarifairesLocal`) : vérification
  d'existence avant écriture, `DomainException` avec message clair,
  `catch (DomainException ex)` ajouté au ViewModel. 5 tests
  nouveaux/étendus, dont un nouveau fichier avec une vraie base SQLite.
  Vérifié réellement (build + tests filtrés + suite complète Client.Tests
  562/563).

- **2026-10-01** (`0731678`, branche `worktree-fix-solde-visible-paiement`,
  base `main` @ `5373538`) — Bug signalé par l'utilisateur : après un
  paiement partiel, rouvrir "Enregistrer un paiement" pour régler le reste
  ne montre nulle part clairement le solde restant (noyé dans le libellé
  concaténé du menu déroulant d'échéancier), alors que le reçu du paiement
  précédent l'affiche en gras et bien visible — incohérence directe.
  Nouvelle propriété `TexteSoldeEcheancierSelectionne` ("Reste à payer sur
  cet échéancier : X FCFA"), affichée en texte clair sous le sélecteur.
  2 tests mis à jour/ajoutés.
  **Première vérification RÉELLE du côté client de toute cette session** :
  découverte que le SDK .NET 10 est bel et bien accessible dans ce sandbox
  via `/home/sidikou/.dotnet/dotnet` (masqué par le SDK 8 du système dans
  le `PATH` par défaut) — mon hypothèse "sandbox limité au .NET 8",
  répétée dans tous les avertissements de vérification précédents de cette
  session, était fausse. `dotnet build` (0 erreur) + `dotnet test --filter
  EnregistrerPaiementViewModelTests` (5/5) confirmés avant ce commit.
  **À partir de maintenant, j'utilise `/home/sidikou/.dotnet/dotnet` pour
  vérifier réellement tout changement client, plus de relecture seule.**
  Revue indépendante : approuvée, un seul point faible relevé (le test de
  nettoyage partait d'un élève `null`, donc ne prouvait rien) — corrigé en
  suivi (`cad4a13`), re-testé (5/5).

- **2026-09-30** (`2298057`, même branche) — **URGENT, build cassé en
  production** : `024b7f3` (entrée juste en dessous) a changé la signature
  de `VersementLigne` sans vérifier tous ses consommateurs dans le reste du
  client — `CalculsPortail.cs` (domaine Portails, jamais touché par ce
  commit, logique de portail parent en libre-service quasi identique à
  celle que je venais d'écrire) construisait encore `VersementLigne` avec
  l'ancien paramètre `AvecRecu`. Confirmé par l'utilisateur via `dotnet
  run` (2 erreurs `CS1739`) **après avoir déjà mergé et poussé sur `main`
  ET `integration/fusion-2026-09-22`**. Corrigé les 2 sites d'appel
  concernés. Vérifié cette fois de façon exhaustive
  (`grep -rn "new VersementLigne("` sur tout `src/GenieSoft.Client/`, pas
  seulement le fichier édité) — leçon retenue pour tout futur changement de
  signature d'un type partagé entre domaines. **Pas de revue indépendante
  cette fois** (correctif mécanique de 2 lignes, urgence de build cassé en
  prod, vérification exhaustive déjà faite) — à repasser en revue a
  posteriori si besoin.

- **2026-09-30** (`024b7f3`, même branche) — Bug signalé par l'utilisateur,
  précisé après clarification (« Documents » ou « Finances » ?) : l'onglet
  **Finances** de la fiche élève restait 100% démonstratif (3 "Versement X
  sur 3" codés en dur, "Voir le reçu" affiché sans jamais naviguer nulle
  part). `VersementLigne.AvecRecu` (bool) remplacé par un vrai `RecuId`
  (`Guid?`, calculé), `ConstruireVersements` construit chaque ligne depuis
  les vrais échéanciers + `IPaiementRepository` (ajouté) : échéancier soldé
  → "Réglé le {date du dernier paiement}" + reçu de ce paiement ;
  échéancier non soldé → badge "À venir" + échéance. Nouvelle commande
  `VoirRecuCommand` : `ContexteRecu.Prochain` + navigation "recu", **même
  patron exact que `FinancesViewModel.VoirRecuCommand`**. En-tête de
  l'onglet recablé sur les mêmes propriétés que la carte "Situation
  financière" (`1b373d7` ci-dessous) — une seule source de vérité entre les
  deux emplacements. 4 tests mis à jour/ajoutés, dont un qui vérifie que
  `VoirRecuCommand` navigue réellement. Non vérifiable par compilation
  (sandbox .NET 8 seulement) — à confirmer par un vrai lancement.

- **2026-09-30** (`1b373d7`, même branche) — Bug signalé par l'utilisateur :
  la carte "Situation financière" de la fiche élève affichait les mêmes
  chiffres codés en dur pour tous les élèves (déjà documenté comme
  démonstratif dans le commentaire de tête d'`ElevesFicheViewModel`, jamais
  corrigé depuis). Câblée sur les échéanciers réels (`GET /api/echeanciers`,
  filtré par `EleveId`, même repository que `FinancesViewModel`) : montant
  dû, barre de progression réelle (réutilise le converter
  `PourcentageEnColonneProgression` déjà utilisé par
  `ClassesListeView`/`StatistiquesView`), résumé de règlement, prochaine
  échéance, statut (mêmes seuils que `PaiementLigne.Statut`, à garder
  synchronisé). État vide ajouté (aucun échéancier). `Mode=OneWay`
  d'emblée sur les 2 nouveaux `Run` liés. 3 nouveaux tests (état vide,
  calcul complet, preuve directe que deux élèves différents affichent
  maintenant des valeurs différentes). Non vérifiable par compilation
  (sandbox .NET 8 seulement) — à confirmer par un vrai lancement.

- **2026-09-30** (`e53db44`, même branche) — Préventif, sur demande
  explicite de l'utilisateur, suite à la revue indépendante de `f8cc3e3`
  ci-dessous : le même motif à risque (`<Run Text="{Binding ...}">` sans
  `Mode` explicite) existe aussi dans `ClassesFicheView.axaml`
  (`CycleAffiche`/`EffectifAffiche`/`SalleAffichee`, 3 `Run`) et
  `ElevesFicheView.axaml` (`MatriculeAffiche`/`ClasseAffichee`, 2 `Run`) —
  ces 2 fichiers sont dans mon périmètre habituel (Classes/Élèves). Même
  correctif (`Mode=OneWay`), avant qu'un vrai plantage ne se produise sur
  ces écrans. **5 autres fichiers signalés par la revue restent hors de ce
  correctif** (hors de mon périmètre) : `TableauDeBordEnseignantView.axaml`,
  `RecuView.axaml`, `CertificatView.axaml`, `PortailParentView.axaml`,
  `PortailEleveView.axaml` — à signaler au collègue, même motif latent.

- **2026-09-30** (`f8cc3e3`, branche `worktree-fix-boucle-tableau-bord`,
  base `integration/fusion-2026-09-22` @ `95feb0a`) — Bug **différent** des
  correctifs de transition ci-dessous : plantage systématique juste après
  une connexion réussie, en arrivant sur le Tableau de bord (stack trace
  fournie par l'utilisateur). Cause : `Avalonia.Data.Core.
  BindingExpression.WriteValueToSource` en boucle infinie jusqu'au
  débordement de pile — 5 `<Run Text="{Binding ..., StringFormat=...}">`
  dans `TableauDeBordView.axaml` sans `Mode` explicite ; `Run.Text` se
  comporte en liaison bidirectionnelle par défaut dans cette version
  d'Avalonia, et la cascade d'héritage de propriétés déclenchée par
  `InlineCollection.Add` (quand le `Run` rejoint l'arbre logique) écrit la
  valeur déjà formatée ("42 élèves") en retour vers la propriété source
  (un `int`), ce qui notifie un changement, relit, réécrit — boucle
  infinie. Correctif : `Mode=OneWay` explicite sur les 5 bindings.
  **`TableauDeBordView.axaml` n'est ni mon périmètre habituel
  (Élèves/Classes/Finances/Paramètres) ni une exception déjà accordée** —
  c'est du code neuf du collègue (Tableau de bord), jamais encore fusionné
  dans `main` à cette date. Corrigé avec l'accord explicite de
  l'utilisateur vu la sévérité (bloque tout accès à l'app après
  connexion). Non vérifiable par compilation (sandbox .NET 8 seulement) ni
  par test automatisé (comportement du moteur de binding Avalonia au
  runtime, pas une logique métier testable via les ViewModels) — XML bien
  formé confirmé, à valider par un vrai lancement.

- **2026-09-30** (`1de7769`, branche
  `worktree-fix-crash-navbar-transitions-v2`) — Le correctif précédent
  (`f98fe1b`/`41f94fa`, entrée juste en dessous) **était insuffisant** :
  l'utilisateur a reproduit un second crash réel identique en cliquant
  "Élèves" juste après avoir visité Paramètres (stack trace à l'identique,
  cette fois via `TextBox`). Correctif cette fois à la source : `Transitions`
  vide directement dans chaque `ControlTheme` partagé (plus de 3
  boutons précis mais TOUS les `Button` de l'app, `TextBox`, `ComboBox`,
  `ToggleSwitch`, `Button.skip-link`) — `Button.axaml`, `Champs.axaml`,
  `Selection.axaml`, `Utilitaires.axaml`. Les 3 surcharges devenues
  redondantes dans `AppShellStyles.axaml` (correctif précédent) retirées.
  **Risque résiduel connu et délibérément non traité** : quelques
  transitions locales à des écrans de liste précis (ex.
  `Border.row-actions` d'`ElevesListeView.axaml`), surface de déclenchement
  beaucoup plus étroite — à corriger en suivi si un crash concret les
  implique. Même avertissement de vérification que le correctif précédent
  (fichiers hors de mon périmètre, non compilable dans ce sandbox net8.0
  seulement, XML bien formé confirmé sur les 5 fichiers).

  **Complément suite à revue indépendante** (`70849c7`, même branche) : la
  revue a trouvé un vrai trou — `Button.Transitions`/`Border.Transitions`
  posés **directement sur l'instance** (voile + volet de consultation
  d'`ElevesListeView.axaml`/`ClassesListeView.axaml`) échappent totalement
  au correctif de base, une valeur locale XAML l'emportant toujours sur un
  `Setter` de `ControlTheme`/`Style`. Corrigé (même traitement, `Transitions`
  vide). Ces 2 fichiers sont dans mon périmètre habituel (Élèves/Classes),
  pas une exception.

- **2026-09-30** (`f98fe1b`, branche
  `worktree-fix-crash-navbar-transitions`) — Correctif urgent, signalé par
  l'utilisateur : clic sur un item de la sidebar (Élèves, Finances au
  minimum) → délai puis, parfois, l'app entière se fermait
  (`NullReferenceException` dans `Avalonia.Animation.TransitionInstance.
  TimerTick`, stack trace fournie par l'utilisateur via `dotnet run`).
  Cause : chaque clic de nav-item détruit et reconstruit tout l'`AppShell`
  (comportement assumé, voir `AppShell.cs`), mais tous les `Button`
  (dont les nav-items) ont une `Transitions` par défaut
  (`Button.axaml:80-86`) qui démarre au clic — le bouton est détruit
  avant la fin de cette transition, bug connu d'Avalonia (horloge
  d'animation qui continue de tourner sur un Visual devenu nul),
  exception hors de portée de tout `try/catch` applicatif. Correctif :
  `Transitions` vide sur `Button.nav-item`
  (`Resources/Controls/AppShellStyles.axaml`). **Fichier hors de mon
  périmètre habituel** (`Resources/Controls/`, coquille de navigation
  partagée, pas un écran Élèves/Classes/Finances/Paramètres) — corrigé
  avec l'accord explicite de l'utilisateur vu la sévérité (crash complet
  de l'app). Non vérifié par compilation réelle (sandbox limité au SDK
  .NET 8) : XML bien formé confirmé, mécanisme de surcharge Style >
  ControlTheme déjà utilisé juste à côté pour `:pointerover`/`.actif`. À
  confirmer par un lancement réel avec des clics rapides répétés sur
  plusieurs items de sidebar.

  **Complément** (`41f94fa`, même branche) : revue indépendante a relevé
  que `Button.sidebar-search` et `Button.org-switcher`, dans le même
  fichier, vivent dans la même `AppShell` détruite au clic et héritent de
  la même `Transitions` par défaut — même risque (survol juste avant un
  clic de nav-item), même correctif appliqué aux deux.

- **2026-09-30** (`e909f6c` + `069a3d8`, branche
  `worktree-verrouille-numero-agrement`) — À la demande de l'utilisateur
  (question de conception sur les champs établissement qui ne devraient
  plus être modifiables après coup, pour éviter des données incohérentes) :
  investigation puis correctif. Secteur (immuable depuis la construction)
  et types d'enseignement actifs (activation définitive) étaient déjà
  correctement verrouillés — aucun changement nécessaire là. Le vrai trou
  était `NumeroAgrement`, librement modifiable via `ModifierIdentite`.
  - `e909f6c` (serveur, Domain/Application/Api) : garde dans
    `Etablissement.ModifierIdentite` qui refuse tout changement de numéro
    une fois défini (première définition et resoumission de la même
    valeur toujours acceptées). Tests Domain 78/78, Application 3/3, Api
    12/12 (intégration HTTP complète) verts. Bonus : corrige un bug
    préexistant sans rapport qui empêchait `GenieSoft.Api.Tests` de
    compiler (`UtilisateursControllerTests` référençait un type
    inexistant `ChangerMotDePasseRequeteApi`, confirmé absent du code,
    déjà présent sur `main`/`integration` avant ce worktree).
  - `069a3d8` (client, `ViewModels/Parametres/` + `Views/Parametres/`,
    exception ponctuelle) : `NumeroAgrementDejaDefini` (même patron que
    `TypeGeneralActif`), verrouille le `TextBox` côté UI. Tests ViewModel
    14/14 verts. **Non vérifié par compilation réelle** (sandbox limité
    au SDK .NET 8, `GenieSoft.Client` cible net10.0) — relecture ligne à
    ligne uniquement, à confirmer via `dotnet run` sur ta machine.

- **2026-09-30** (`cfacb06`, branche `worktree-fix-build-financesview`) —
  Correctif urgent : `6b3e8b0` ("Assigner des frais") cassait le build réel
  (Avalonia AVLN3000, `PageHeader.Actions` n'accepte qu'un seul enfant),
  jamais détecté dans mon sandbox faute de SDK .NET 10 pour compiler
  `GenieSoft.Client`. Les 2 boutons enveloppés dans un `StackPanel`, même
  patron que partout ailleurs. **Point de vigilance pour moi (et pour toi
  si jamais tu passes derrière mes commits UI de ce lot) : toute édition de
  `PageHeader.Actions` avec plus d'un enfant DOIT être enveloppée dans un
  conteneur (`StackPanel` habituellement) — sinon build cassé, invisible
  sans un vrai SDK .NET 10 pour compiler.**

- **2026-09-30** (`6b3e8b0`, branche `worktree-fix-assigner-frais`) —
  Corrige une vraie impasse sur Finances, trouvée en testant l'appli à la
  main : "Assigner des frais" (créer le premier échéancier d'un élève)
  n'existait QUE dans le menu "…" d'une ligne déjà existante du tableau —
  or les lignes sont reconstruites uniquement à partir des échéanciers déjà
  existants, donc un élève sans aucun échéancier n'a aucune ligne et donc
  aucun moyen d'atteindre cette action pour la première fois, malgré le
  message d'état vide qui promettait ce parcours. Nouveau
  `AssignerFraisCommand` (bandeau d'en-tête + bouton direct dans l'état
  vide) qui ouvre la même modale avec `eleveInitial=null` — le ComboBox
  élève de la modale existait déjà et devient visible automatiquement dans
  ce cas (`EleveModifiable`), aucune modification de la modale elle-même
  nécessaire. Exception ponctuelle UI toujours en vigueur (section 3) : ce
  commit touche `FinancesViewModel.cs`/`FinancesView.axaml`. Revue
  indépendante : Approved sans réserve.

- **2026-09-30** (`137bc39`, branche `worktree-fix-recherche-eleves`) —
  Corrige #8 (barre de recherche Élèves), resté hors périmètre du lot
  précédent. `ElevesListeViewModel.TermeRecherche` était déjà liée au
  `TextBox` mais ne filtrait jamais rien (documenté ainsi dans le code :
  "aucun endpoint de recherche encore") — en réalité `AppliquerFiltre()`
  filtre déjà entièrement côté client sur `Lignes` (chargée en entier),
  donc pas besoin d'endpoint : ajout d'un troisième `Where()` (nom/prénom ou
  matricule, insensible à la casse) au pipeline déjà existant
  (statut → classe → texte), combiné en ET avec les filtres précédents.
  Exception ponctuelle UI toujours en vigueur (section 3) : ce commit touche
  `ElevesListeViewModel.cs`. 4 nouveaux tests dans
  `ElevesListeViewModelFiltreTests.cs`. Revue indépendante : Approved sans
  réserve bloquante.

- **2026-09-30** (`4082c8f`, `c51e175`, `7919cc2`, `176e6b1`, branche
  `worktree-bugs-eleves-1-a-6`) — Lot de correctifs UI/données trouvés en
  testant l'appli à la main sur le domaine Élèves (9 points, détail complet
  et statut de chacun en section 3 ci-dessus, exception ponctuelle autorisée
  par Sidikou). Corrigés : #6 doublons d'inscription (`4082c8f`), #2 niveau
  de classe figé en dur (`c51e175`), #5 bouton "Inscrire" caché dans le menu
  "…" (`7919cc2`), #3 plancher EDT à 7h au lieu de 8h (`176e6b1`, partiel).

  **#4 (journal audit), laissé de côté sur décision de Sidikou — trace
  complète pour qui reprend ce point plus tard :**
  ```
  Unhandled exception. System.NullReferenceException: Object reference not set to an instance of an object.
     at Avalonia.Animation.TransitionInstance.TimerTick(TimeSpan t)
     at Avalonia.Reactive.LightweightObservableBase`1.PublishNext(T value)
     at Avalonia.Animation.ClockBase.Pulse(TimeSpan systemTime)
     at Avalonia.Media.MediaContext.RenderCore()
     at Avalonia.Media.MediaContext.Render()
     at Avalonia.Threading.DispatcherOperation.InvokeCore()
     at Avalonia.Threading.DispatcherOperation.Execute()
     at Avalonia.Threading.Dispatcher.ExecuteJobsCore(Boolean fromExplicitBackgroundProcessingCallback)
     at Avalonia.X11.X11PlatformThreading.RunLoop(CancellationToken cancellationToken)
     at Avalonia.Threading.DispatcherFrame.Run(IControlledDispatcherImpl impl)
     at Avalonia.Threading.Dispatcher.PushFrame(DispatcherFrame frame)
     at Avalonia.Threading.Dispatcher.MainLoop(CancellationToken cancellationToken)
     at Avalonia.Controls.ApplicationLifetimes.ClassicDesktopStyleApplicationLifetime.StartCore(String[] args)
  ```
  Aucune ligne du projet dans la trace — bug interne au pipeline de rendu/
  animation d'Avalonia (l'horloge d'une transition continue de "tick" après
  la destruction de son contrôle cible), pas notre code. Reproduit en cliquant
  "Consulter journal d'audit" mais pourrait théoriquement survenir sur
  n'importe quel écran utilisant une transition (styles partagés
  `Resources/Controls/*.axaml`, pas quelque chose de spécifique à
  `JournalAuditView`). Pistes pour qui reprend ce point : vérifier si une
  version plus récente d'Avalonia corrige ce bug connu, ou identifier quelle
  transition précise est en cause et la désactiver ciblée.

  **Seconde moitié de #3 non résolue** : sur un créneau EDT unique qui dure
  plusieurs heures d'affilée, la matière ne serait visible que sur la
  dernière heure (confirmé par Sidikou : un seul créneau, pas plusieurs
  créneaux consécutifs). Vérifié en lecture de code
  (`EmploiDuTempsViewModel.ReprojeterGrille` : un seul `BlocCreneauEdt` par
  créneau, Height calculée sur la durée complète ; `EmploiDuTempsView.axaml` :
  `StackPanel` avec Matiere en premier enfant, `VerticalContentAlignment=
  Stretch` sur le bouton, repères d'heure dans une colonne séparée donc pas
  de superposition) sans trouver de cause certaine. Pas de correctif tenté à
  l'aveugle — besoin d'un outil GUI ou d'une session devant l'écran pour
  vraiment reproduire.

- **2026-09-30** (`08ad2ff`, `20002d5`, branche `worktree-fix-concurrence-chiffrement-base-locale`) —
  Corrige un gel définitif au premier lancement du client suivant la fusion du
  chiffrement SQLCipher (RAPPORT.md §28), signalé en production sur mon propre
  poste et diagnostiqué en direct (process en état `D`, CPU ~0%, fichiers
  `.chiffrement-tmp`/`.chiffrement-tmp-journal` orphelins sur disque). Root
  cause mesurée par instrumentation (pas supposée) : `sqlcipher_export`
  (`ChiffrementBaseLocale.MigrerVersChiffreSiNecessaire`) fait un `fsync`
  après chaque table créée sur la base temporaire attachée
  (`synchronous=FULL` par défaut) — 54,6 secondes mesurées pour les ~70
  tables du schéma, contre 0,8 seconde avec `PRAGMA chiffree.synchronous=OFF`
  juste avant l'export (sûr : le fichier temporaire est jetable tant que
  `File.Replace` n'a pas eu lieu, aucune donnée réelle n'est jamais exposée
  en clair). Ajoute aussi un verrou (`VerrouChiffrement`) car
  `GenieSoftLocalDbContext.OuvrirBaseParDefaut()` est appelée indépendamment
  par une trentaine de `Service*Local`, chacun pouvant migrer/générer une clé
  en même temps au tout premier démarrage — une revue indépendante a trouvé
  un second point non protégé (`ObtenirOuCreerCle`, course check-then-write
  sur la génération de la clé), corrigé dans le même lot en étendant le même
  verrou. `ChiffrementBaseLocaleTests` : 8/8, ~10 secondes (contre plus d'une
  minute avant le correctif du fsync). Si tu touches un jour
  `ChiffrementBaseLocale.cs` : les deux méthodes publiques sont maintenant
  protégées par le même verrou process-wide, à conserver.
- **2026-09-29** (`fa75f33`, branche `worktree-fix-ordre-outbox-finances`) —
  Corrige le flake `Un_paiement_et_son_echeancier_crees_via_le_repository_local_...`
  identifié et root-causé pendant le fix-wave de la revue finale pagination
  (`d5263ef`) : `OutboxSaveChangesInterceptor.Enfiler` donne le même
  `DateEnregistrement` à toutes les lignes créées dans un même `SaveChanges`,
  donc `PousserAsync` (tri par cette seule date) pouvait pousser `Paiement`
  avant `Recu` qu'il référence via `RecuId` → rejet FK côté serveur. Ajoute
  `EntitesSynchronisables.ObtenirOrdre(nomTable)` (position dans la liste
  canonique, déjà dans l'ordre de dépendance — `Recu` avant `Paiement`) et
  trie désormais `PousserAsync` en deux passes : date (stable), puis ordre
  de dépendance. Nouveau test déterministe dans
  `MoteurSynchronisationQuarantaineTests` qui reproduit le bug exactement
  (deux `ChangementSortant` au même horodatage, "paiement" inséré avant
  "recu") sans dépendre du hasard. `Client.Data.Tests` : 40/40 (le test
  bout-en-bout auparavant flaky est maintenant stable) ; `Domain.Tests`
  (`EntitesSynchronisablesTests`) : 15/15. Pas de migration, pas de
  changement de schéma.
- **2026-09-29** (`5a63635`, branche `worktree-fix-ordre-outbox-finances`,
  suite de `fa75f33`) — Une revue indépendante du correctif Paiement/Recu a
  trouvé la même classe de bug ailleurs dans `EntitesSynchronisables.Types` :
  `Etablissement` était déclaré quasiment en fin de liste alors que des
  dizaines d'entités le référencent par FK (`EntiteEtablissement.EtablissementId`)
  — exploitable via `AmorcerEtablissementHandler` (Etablissement + Utilisateur +
  UtilisateurRole dans un même `SaveChanges`, donc reproductible en offline via
  `LocalUnitOfWork`). Déplacé en tête de liste. Deux autres paires inversées
  corrigées au passage : `TypeDocument` avant `DocumentEleve`, `Appareil` avant
  `JournalSynchronisation`/`JournalConflit`. 3 nouveaux tests de régression
  dans `EntitesSynchronisablesTests` (une assertion d'ordre par paire).
  `Domain.Tests` : 18/18 ; `AmorcerEtablissementHandlerTests` : 3/3.
- **2026-09-29 17:24** (`eed29cd`, branche `worktree-pagination-sync-pull`,
  suite du lot pagination `/api/sync/pull` — `6c74e4d`, `ff545a4`) — Applique
  les deux correctifs "Important" (I1, I2) demandés par la revue finale du
  lot (`.superpowers/sdd/2026-09-29-pagination-sync-pull/final-review-report.md`) :
  dans `MoteurSynchronisation.cs`, la boucle de pull "jusqu'à épuisement" ne
  continue plus que si le curseur a réellement avancé (`curseur >
  curseurPrecedent`), en plus de `PlusDeChangements` — évite une boucle
  infinie si le serveur renvoie un jour `PlusDeChangements = true` sans
  faire progresser le curseur ; et `ChangeTracker.Clear()` après application
  réussie d'un lot reçu, pour ne pas laisser grossir sans borne les entités
  suivies sur un cycle à plusieurs pages. Nouveau test couvrant I1
  (`La_boucle_s_arrete_si_le_curseur_n_avance_plus_meme_quand_PlusDeChangements_reste_vrai`).
  `MoteurSynchronisationQuarantaineTests` + `SynchronisationBoutEnBoutTests`
  relancés une fois : 36/37 — le seul échec est **encore**
  `Un_paiement_et_son_echeancier_crees_via_le_repository_local_...` (voir
  les entrées plus bas, flake déjà connu et documenté plusieurs fois). Cette
  fois-ci j'ai creusé la vraie cause plutôt que de simplement la constater :
  ce n'est pas aléatoire au sens propre, c'est un défaut d'ordonnancement de
  l'Outbox — `OutboxSaveChangesInterceptor.Enfiler` capture un seul
  `DateTime.UtcNow` pour tout un `SaveChanges`, donc échéancier/paiement/
  reçu/synthèse créés ensemble partagent le même `DateEnregistrement` ;
  `PousserAsync` trie avec `OrderBy(DateEnregistrement)` seul, un tri
  instable sur ces égalités, donc `recu` peut se retrouver poussé après
  `paiement` qui le référence par FK → rejet serveur
  (`FK_paiement_recu_recu_id`), d'où `Actual: 3` au lieu de `4`. Confirmé
  indépendant de I1/I2 par bissection stricte (revert temporaire vers
  `HEAD^`, 3 exécutions isolées du même test : passé/échoué/passé — même
  erreur FK dans le cas échoué). Piste de correctif pour qui reprend ce
  flake : horodater chaque ligne d'Outbox individuellement dans la boucle
  `Enfiler`, ou trier le push par dépendances plutôt que par timestamp.
  Rapport complet :
  `.superpowers/sdd/2026-09-29-pagination-sync-pull/fix-wave-final-review-report.md`.
- **2026-09-29** (`d490f98`, spec seule — **chantier abandonné avant toute
  implémentation**) — Spec écrite pour chiffrer au repos la base SQLite
  locale (SQLCipher, recommandation `RAPPORT.md` §10.6) :
  `docs/superpowers/specs/2026-09-28-chiffrement-sqlite-locale-design.md`,
  toujours présente sur `main` comme trace de la conception validée à ce
  moment-là. Un plan d'implémentation avait été écrit et l'exécution
  démarrée (bascule des paquets NuGet vers `SQLitePCLRaw.
  bundle_e_sqlcipher`) dans un worktree isolé, jamais commitée — **arrêté
  immédiatement sur consigne de l'utilisateur** : toi (le collègue) avais
  déjà démarré le même chantier de ton côté au même moment. Aucun fichier
  de ce lot n'a atteint `main` au-delà de la spec elle-même ; worktree
  supprimé. **Si tu reprends ce chantier**, la spec reste un point de
  départ valide (décisions déjà actées : Windows = DPAPI, Linux =
  `secret-tool`/Secret Service avec repli vers un fichier local à
  permissions restreintes si indisponible, pas de migration in-place des
  bases existantes non chiffrées) — à valider avec Sidikou si ton
  approche diffère, pour éviter un second aller-retour.
- **2026-09-28** (`be17f33`, branche `worktree-fix-migrations-locales-catchup`) —
  Corrige un vrai bug de production trouvé en testant l'écran de connexion sur
  un poste réel juste après la fusion du lot hors-ligne (ci-dessous) : la base
  locale de ce poste a une table `Etablissement` (majuscule initiale, résidu
  antérieur à la convention snake_case), pas `etablissement`.
  `CreerTableSiAbsente` (`MigrationsLocales.cs`) vérifiait son existence par
  comparaison de chaîne sensible à la casse — ne la trouvait pas, tentait de
  la recréer, SQLite refusait (lui résout les noms sans distinction de
  casse) avec `table "etablissement" already exists`. L'exception, levée à
  la construction de `ServiceAuthLocale` (donc de `ConnexionViewModel`),
  était avalée silencieusement par le sélecteur d'écrans de démonstration
  (`MainViewModel`) — aucun message, l'écran ne s'affichait juste pas.
  Root-cause confirmée en copiant le vrai fichier du poste (contourné sur le
  moment en le renommant) et en relançant `MigrationsLocales.Appliquer`
  dessus directement, avant de corriger (`COLLATE NOCASE` sur la vérification
  d'existence) et d'écrire un test autonome reproduisant le même scénario
  sans dépendre du fichier réel. `Client.Data.Tests` complet relancé une
  fois : 141/142 (le seul échec est le flake Paiement/Échéancier déjà
  documenté plus bas, sans rapport).
- **2026-09-23 17:46 → 2026-09-27 17:10** (`b72d9ea`..`83a3ba1`, 13 commits,
  branche `worktree-hors-ligne-edt-stages-parametres-examens`, plan
  `.superpowers/sdd/2026-09-23-hors-ligne-edt-stages-parametres-examens/`) —
  Lot "résistance au hors-ligne" pour Emploi du temps, Stages, Paramètres,
  Examens (spec
  `docs/superpowers/specs/2026-09-23-hors-ligne-edt-stages-parametres-examens-design.md`),
  exécuté en 8 tâches via subagent-driven-development. **Cette entrée
  résume tout le lot ; la Tâche 7 (`8396562`) a déjà sa propre entrée
  détaillée juste en dessous, non dupliquée ici.**
  - Tâche 1 (`9722285`) : `CreneauEdt` (déjà synchronisé) —
    `LocalCreneauEdtRepository` + `ServiceCreneauxEdtLocal`.
  - Tâches 2-3 (`36243c8`, `e778146`, `4f95e14`, `2b364e8`) : `Stage`
    rejoint `EntitesSynchronisables` (décision confirmée : synchro
    complète, pas suppression logique seule). En cours de route, la
    génération de sa migration EF a révélé une dérive pré-existante (issue
    de mon propre merge antérieur `794d000`) du fichier de cache
    `GenieSoftDbContextModelSnapshot.cs` sur ~40 tables déjà synchronisées
    — corrigée en 2 temps : une première migration de rattrapage
    (`36243c8`) puis, après qu'un vrai test Postgres (Testcontainers) a
    montré qu'elle rejouait des colonnes déjà réellement présentes, un
    correctif (`2b364e8`) qui neutralise ces opérations redondantes. Aucun
    impact sur une base déjà à jour ; le fichier de cache lui-même
    (jamais consulté par `database update`, seulement par `migrations
    add`) est désormais exact. `LocalStageRepository` +
    `ServiceStagesLocal` + preuve de synchro bout-en-bout.
    Mécanisme neuf construit à cette occasion : `CreerTableSiAbsente`
    (`MigrationsLocales.cs`) — fait apparaître une table neuve sur une
    base locale SQLite déjà existante (`EnsureCreated()` ne le fait jamais
    sur un fichier déjà présent), réutilisé tel quel par toutes les tâches
    suivantes.
  - Tâche 4 (`65df39e`) : 6 entités déjà synchronisées avec configuration
    déjà partagée — `Filiere`, `TypeFiliere`, `TypeFrais`, `PeriodeFrais`,
    `Appareil`, `EtablissementCycleActif` : repositories + services locaux
    seulement (pas de migration nécessaire).
  - Tâche 5 (`a4fad01`) : `EtablissementTypeEnseignementActif` rejoint le
    registre (configuration déjà partagée, état intermédiaire laissé par
    une session antérieure) — migration + repository + service.
  - Tâche 6 (`22598b7`) : `GrilleTarifaire` rejoint le registre
    (configuration déplacée d'`Infrastructure`), migration + repository +
    service qui résout ses champs dénormalisés (nom du type de frais,
    libellé de la période) via les repositories locaux de la Tâche 4.
    `EntitesArchivablesSansSynchronisation` (`GenieSoftDbContext.cs`)
    devient vide (Stage puis GrilleTarifaire en étaient les 2 seules
    entrées) — tableau et mécanisme conservés avec un commentaire à jour,
    au cas où une future entité de référence légère en ait besoin.
  - Tâche 7 (`8396562`) : voir l'entrée détaillée juste en dessous.
  - Tâche 8 (`916de51`) : `SessionExamen` + `CandidatExamen` généralisés
    ensemble (relation maître-détail, une seule migration pour les deux) —
    `ServiceSessionsExamenLocal` reproduit fidèlement, vérifié ligne à
    ligne contre les handlers serveur réels, la logique de peuplement des
    candidats à la création d'une session et la transition automatique de
    statut à la réception des résultats.
  - Revue finale de branche transversale (modèle le plus capable, portant
    sur les 12 commits du plan pris ensemble) : verdict "Ready to merge:
    With fixes" — 4 findings **Important**, invisibles aux 8 revues
    tâche-par-tâche parce qu'aucune ne comparait les repositories/services
    entre eux (seulement chacun à son propre homologue serveur) :
    `LocalStageRepository` et `LocalFiliereRepository` avaient perdu le
    filtre d'archivage (`!EstSupprime`) que leurs homologues serveur
    appliquent ; `ServiceGrillesTarifairesLocal` levait une exception
    technique non interceptée (`.First(...)`) au lieu du repli `"?"` du
    serveur sur une référence absente du cache local partiel ;
    `ServiceFilieresLocal.CreerFiliereAsync` ne revalidait pas le type de
    filière référencé comme le fait le serveur. **Vague de correction
    unique (`83a3ba1`)** : les 4 corrigés à l'identique du comportement
    serveur, avec tests RED→GREEN pour chacun. Effet de bord découvert et
    corrigé au passage : une vraie race condition (confirmée par un test
    d'ablation, pas hypothétique) sur le champ statique
    `ConfigurationClient.Actuelle` entre classes de test xUnit exécutées
    en parallèle — corrigée par une collection de tests non-parallèle,
    changement test-only touchant au passage une ligne d'un fichier de
    test préexistant (`ServiceAuthLocaleTests.cs`). Re-revue ciblée :
    approuvée sans réserve.
  - **Ce qui reste hors de ce lot, dans ta zone** : le recâblage des
    ViewModels concernés (`EmploiDuTempsViewModel`, `CreneauEdtViewModel`,
    `StagesListeViewModel`, `StageViewModel`, `ParametresViewModel`,
    `ExamensViewModel`) pour utiliser les nouvelles versions `*Local` —
    un changement d'une ligne par ViewModel (`new ServiceX()` →
    `new ServiceXLocal()`), les nouveaux services implémentant exactement
    les mêmes interfaces client que leurs équivalents HTTP. Tant que ce
    recâblage n'est pas fait, ces 4 écrans continuent de fonctionner en
    HTTP direct comme avant — ce lot livre la capacité hors ligne, pas
    encore le comportement hors ligne réel des écrans.
  - **Points pré-existants signalés, hors périmètre de ce lot, non
    corrigés** : `tests/GenieSoft.Api.Tests` ne compile pas
    (`ChangerMotDePasseRequeteApi` manquant dans
    `UtilisateursControllerTests.cs`, introduit par le commit `7ac27e3`,
    antérieur à ce lot) — empêche de lancer les tests serveur de la
    Tâche 8 ; un flake déjà connu et documenté sur
    `Un_paiement_et_son_echeancier_crees_via_le_repository_local_...`
    (absence de tie-break dans `MoteurSynchronisation`'s
    `OrderBy(DateEnregistrement)` pour des changements de même
    transaction).
  - Fichiers ajoutés à mes zones habituelles (voir liste plus bas) :
    `LocalCreneauEdtRepository.cs`, `LocalStageRepository.cs`,
    `LocalFiliereRepository.cs`, `LocalTypeFiliereRepository.cs`,
    `LocalTypeFraisRepository.cs`, `LocalPeriodeFraisRepository.cs`,
    `LocalAppareilRepository.cs`, `LocalEtablissementCycleActifRepository.cs`,
    `LocalEtablissementTypeEnseignementActifRepository.cs`,
    `LocalGrilleTarifaireRepository.cs`, `LocalEtablissementRepository.cs`,
    `LocalSessionExamenRepository.cs`, `LocalCandidatExamenRepository.cs`
    (`GenieSoft.Client.Data/`) et leurs `Service*Local.cs` correspondants
    (`GenieSoft.Client/Services/`) — aucun fichier `ViewModels/`, `Views/`
    ou `Controls/` touché.
- **2026-09-27 14:57** (`8396562`, branche
  `worktree-hors-ligne-edt-stages-parametres-examens`, Tâche 7 du plan
  `.superpowers/sdd/2026-09-23-hors-ligne-edt-stages-parametres-examens/`) —
  `Etablissement` rejoint `EntitesSynchronisables` : cas particulier du
  registre (l'entité EST l'établissement, `Id == EtablissementId` partout
  ailleurs, une seule ligne par établissement, jamais créée par un
  repository local — naît côté serveur à l'amorçage). Configuration
  déplacée vers `Persistence.Commun`, migration EF (4 colonnes de synchro,
  aucune n'existait avant), étape 6 de `MigrationsLocales`,
  `LocalEtablissementRepository` + `ServiceEtablissementLocal` (code repris
  du brief, noms de DTO vérifiés identiques au réel). **Bug pré-existant
  trouvé et corrigé en écrivant la preuve bout-en-bout** :
  `EntiteEtablissementHelper.ObtenirEtablissementId` ne reconnaissait pas
  `Etablissement` lui-même (ni `EntiteEtablissement` ni
  `IEntiteHybrideEtablissement`), donc `JournalisationServeurInterceptor` ne
  journalisait jamais sa création à l'amorçage — aucun appareil ne pouvait
  jamais le recevoir par synchro. Un cas ajouté au helper
  (`Etablissement e => e.Id`), TDD complet (RED confirmé avant correctif).
  Fichiers dans les zones déjà déclarées ci-dessus, rien de nouveau à
  ajouter à la liste. **Point de vigilance signalé, pas corrigé (hors
  périmètre de cette tâche)** : en relançant toute la classe
  `SynchronisationBoutEnBoutTests` par prudence,
  `Un_paiement_et_son_echeancier_crees_via_le_repository_local_...` échoue
  (`Expected: 4, Actual: 3`) — vérifié identique sur le commit de départ
  `22598b7` (isolation stricte via `git checkout 22598b7 -- .` + suppression
  des fichiers non trackés de cette tâche), donc pré-existant et sans
  rapport avec ce commit. Rapport complet :
  `.superpowers/sdd/2026-09-23-hors-ligne-edt-stages-parametres-examens/task-7-report.md`.
- **2026-09-23** — Fusion du lot "robustesse synchro/base locale/serveur"
  (ci-dessous) avec le travail poussé en parallèle sur
  `origin/integration/fusion-2026-09-22` (EDT, Stages, Paramètres, lecture
  du journal d'audit, puis Documents et navigation Utilisateurs→Fiche,
  poussés en 2 vagues pendant la fusion). Faite en 2 étapes dans un
  worktree d'essai avant de toucher `main`, chacune vérifiée (build complet
  + tests) avant d'être proposée :
  - **Étape 1** (`794d000` + doc `1dccfa4`, fusion de `7114f60`) — 8
    conflits réels : mot de passe (`Utilisateur.cs`,
    `UtilisateursController.cs` — l'autre côté avait construit la même
    fonctionnalité en parallèle, avec un écran Paramètres déjà fini et
    testé ; tranché en gardant notre logique plus complète mais en
    reprenant son nom de champ `MotDePasseActuel` pour que son écran n'ait
    rien à changer) et 6 fichiers de tests (conflits positionnels,
    contenu des deux côtés conservé). Une collision de namespace
    (`GenieSoft.Application.JournalAudit`, ajouté en face pour la lecture
    du journal, masquait notre entité `JournalAudit` dans 12 sites)
    résolue par qualification complète du type, sans toucher au code d'en
    face. `Etablissement.cs` a fusionné proprement mais avait 3 nouveaux
    champs éditables sans borne — ajoutées. `dotnet build` propre sur
    toute la pile, y compris le client Avalonia (net10).
    `Domain.Tests` 609/609, `Application.Tests` 345/345,
    `Client.Data.Tests` 102/103 (1 échec : voir point de vigilance
    ci-dessous, pré-existant, non lié à cette fusion).
  - **Étape 2** (`d9950b4`, fusion de `2f7c23c`) — un seul conflit réel,
    sur `RAPPORT.md` (deux sections "11" ajoutées en parallèle,
    renumérotées). Le reste (Documents câblé en local, navigation
    Utilisateurs→Fiche) est entré sans conflit. `Client.Tests` 407/409 (2
    échecs pré-existants, mêmes fichiers jamais touchés par une fusion).
  - Les deux fusions ont été de simples avances rapides pour Sidikou
    (`git merge worktree-integration-fusion-2026-09-22-essai`), aucun
    conflit à résoudre de son côté.
  - **Point de vigilance découvert pendant la fusion (pas causé par
    elle)** : le test `SynchronisationBoutEnBoutTests.
    Un_paiement_et_son_echeancier_crees_via_le_repository_local_...`
    (lot robustesse) et deux tests côté client
    (`ServiceAuthLocaleTests.SeConnecterAsync_leve_une_exception_pour_un_compte_verrouille`,
    `ParametresViewModelTests.SelectionnerThemeSombre_...`) passent seuls
    mais échouent systématiquement en suite complète — état
    statique/partagé et absence de départage stable dans l'ordre de
    synchro, combinés au parallélisme par défaut des classes de test
    xUnit. Aucun des fichiers en cause n'a été touché par ces fusions.
    Diagnostiqué (pas corrigé) : détail dans `RAPPORT.md` section 11.
  - Migration EF du mot de passe appliquée à Postgres après la fusion.
    Poussé vers `hacbot-backend` (fusion robustesse seule) ; les 2
    fusions ci-dessus **pas encore poussées vers GitHub** au moment de
    cette entrée — à faire par Sidikou.
- **2026-09-22** (`b01dc34`..`437d014`, 17 commits, branche
  `worktree-robustesse-synchro-serveur`, **fusionnée dans `main` le
  2026-09-23, voir l'entrée du 2026-09-23 plus haut pour les détails de la
  fusion avec le travail en parallèle**. Au moment de l'écriture de cette
  entrée, la branche était
  fusionnée**) — Lot "robustesse synchro/base locale/serveur", résumé en
  section 3 ci-dessus. Exécuté via `subagent-driven-development`, 10 tâches
  du plan `docs/superpowers/plans/2026-09-22-robustesse-synchro-serveur.md`
  + 1 vague de correction issue de la revue finale, chaque tâche revue
  indépendamment (parfois avec sa propre vague de correction) :
  - T1 (`79a2866`) — isolation par élément au push serveur pour les clients
    à jour (`VersionProtocole >= 2`, statut `"Rejete"` + motif) ; un ancien
    client garde le comportement historique (tout ou rien).
  - T2 (`7799ca2`) — `MigrationsLocales` (versions de schéma SQLite via
    `PRAGMA user_version`, verrouillage `BEGIN IMMEDIATE`), colonnes de
    quarantaine sur `ChangementSortant`, table `parametre_local`, dossier de
    données et identifiant d'appareil protégés contre l'écriture concurrente.
  - T3 (`ea07436` + correctif `e395c86`) — quarantaine client après 3 rejets,
    réception résiliente à un élément défectueux isolé (le lot n'est plus
    perdu en bloc). Correctif : un résultat "Rejete" fait maintenant
    toujours foi sur un doublon de résultat pour le même id (protection
    contre un ancien serveur non isolé par élément), et le curseur
    n'avance plus si tout un lot reçu a échoué.
  - T4 (`ab9e6b1`) — curseur de synchro persisté (`StockageCurseur`, table
    `parametre_local`) au lieu de rester en mémoire (perdu à chaque
    redémarrage) ; câblage dans les 2 seuls fichiers client autorisés
    (`ServiceSynchronisationArrierePlan.cs`, `ServiceElevesLocal.cs` —
    celui-ci gagne aussi l'écriture de `HistoriqueStatutEleve` en local,
    absente depuis le lot 3a).
  - T5 (`60b9a98`) — `Utilisateur.DoitChangerMotDePasse` + méthodes
    domaine `ChangerMotDePasse`/`ReinitialiserMotDePasse`, migration EF
    `AjouterDoitChangerMotDePasse` (1 colonne additive, **pas encore
    appliquée à Postgres**), étape 2 de `MigrationsLocales` en miroir.
  - T6 (`25006b7` + correctif `1864020`) — commandes et points d'accès
    `POST api/utilisateurs/moi/mot-de-passe` (utilisateur) et
    `POST api/utilisateurs/{id}/reinitialiser-mot-de-passe` (admin, même
    établissement, permission `utilisateur.modifier` existante). Correctif :
    un changement réussi remet maintenant à zéro le compteur d'échecs de
    connexion (sinon une faute de frappe sur l'ancien mot de passe pouvait
    verrouiller le compte 15 min juste après un changement réussi).
  - T7 (`6dd23cd` + renfort de tests `960a70a`) — `JournalAudit` écrit pour
    la première fois : paiements, annulations de reçu, comptes/mots de
    passe, y compris les paiements créés hors ligne et poussés par la
    synchro (jamais de secret dans les valeurs stockées, même transaction
    que l'action métier, aucune trace si l'élément est rejeté).
  - T8/T9/T10 (`223b870`, `3a58597`, `ec2174d`) — assistant `Garde` partagé
    (longueur de chaîne, précision `decimal`) posé et appliqué à ~44
    entités du domaine en 3 lots alphabétiques (A-H, I-P, R-Z) : la base
    locale SQLite n'imposant aucune borne (contrairement à Postgres), une
    saisie hors ligne trop longue échoue maintenant immédiatement côté
    domaine au lieu d'échouer confusément à la synchro. **T9 a été stoppée
    par Sidikou juste avant sa propre régression finale** ("arrête ici") ;
    j'ai vérifié indépendamment (build propre, 469/469 `Domain.Tests`) puis
    committé sur son accord explicit ("oui, commit-les"), et fait rattraper
    la revue de tâche manquante après coup — approuvée, 1 point mineur
    documenté (`LigneBulletin.Appreciation` borné côté config mais sans
    aucun mutateur aujourd'hui, donc rien à garder).
  - Revue finale de branche (14 commits, 134 fichiers, modèle le plus
    capable) : prête à fusionner, 2 nouveaux écarts trouvés et corrigés
    dans `437d014` (l'entité `Etablissement` avait été oubliée des 3 lots
    de bornes ; `MigrationsLocales` prenait un verrou d'écriture à chaque
    ouverture de base même quand le schéma était déjà à jour — correctif
    mesuré, 28s→19s sur la suite locale). Revue ciblée du correctif :
    approuvée sans réserve.
  Points de vigilance sciemment parqués (aucun n'est bloquant) : pas
  d'écran client pour changer son mot de passe ni pour consulter le
  journal d'audit (voir section 3) ; un item de pull définitivement mauvais
  et seul dans son lot peut geler la réception jusqu'à ce qu'un autre
  changement arrive (auto-guérison sous activité normale) ; la fusion de
  synchro contourne `Garde` par réflexion — connu et documenté dès la spec,
  compensé par la quarantaine ; `Utilisateur.Telephone`/`Email` et
  `Etablissement.NomSignataire`/`FonctionSignataire`/`NumeroAgrement` sont
  bornés côté config mais n'ont aucun mutateur aujourd'hui (même situation
  que `LigneBulletin.Appreciation`) ; `ServiceElevesLocal.ChangerStatutAsync`
  n'a pas de test automatisé (chemin de base locale fixe, coût jugé trop
  élevé pour ce lot). Migration du mot de passe appliquée à Postgres le
  2026-09-23 (`dotnet ef database update`). Push vers GitHub : voir
  l'entrée du 2026-09-23 plus haut.
- **2026-09-21** (`f73624d` + ce commit de documentation) — Documents,
  **couche données uniquement** (aucun fichier du projet
  `GenieSoft.Client`) : `LocalDocumentGenereRepository`, ses 2 tests
  unitaires, une preuve de synchro bout en bout (un document créé sur un
  appareil arrive sur un second), et la borne de longueur de
  `TypeDocument` dans `DocumentGenere`. Seuls les tests concernés ont été
  lancés (7 domaine, 2 repository, 1 bout en bout) — décision de Sidikou :
  ne pas lancer les suites sans rapport. L'écran reste à faire côté
  client : voir la section 3.
- **2026-09-21** (`7594e94`) — Le lot 3e (Statistiques) est **fusionné
  dans `main`** en avance rapide (`3fbb4c0..c49a84e`) après accord du
  collègue ; suite de tests du client relancée sur le résultat fusionné
  (299 réussis, 1 ignoré, 0 échec). Documents corrigés : les mentions
  "non fusionné, à valider avec le collègue" (section 3, section 6quaterdecies
  du document d'état) sont retirées. Le worktree et la branche du lot sont
  supprimés.
- **2026-09-21** (`0746ee7` + `c49a84e`) — Vague de
  correction issue de la revue finale du lot 3e (toujours **non fusionné,
  à valider avec le collègue**). Trois défauts de données reproduits par
  des tests-sondes : effectif compté par inscription et non par élève (un
  transfert comptait deux fois) ; cycle Primaire ni filtrable ni affiché
  (**écart assumé par rapport à la spec** : il est maintenant dans le
  périmètre, avec un groupe masqué s'il est vide et une tranche d'âge
  "< 11 ans") ; sexe comparé en chaîne exacte (une valeur "F" arrivée par
  synchronisation disparaissait sans signal). Tests du filtre Année ajoutés
  (il n'en avait aucun), accord "1 fille". Mêmes 3 fichiers de code que
  listés en section 3, rien de plus. Détail en section 6quaterdecies du
  document d'état, y compris le risque Avalonia (liste déroulante avec
  `ItemsSource` + `SelectedIndex` liés) désormais tranché par
  l'expérience.
- **2026-09-21** (`4041c0b`) — Documents mis à jour pour le lot 3e
  (Statistiques), branche `worktree-lot-3e-statistiques`, **non fusionnée,
  à valider avec le collègue avant fusion** (voir l'avertissement en
  section 3 : le lot a été démarré sans la coordination que ce document
  demande). Corrige aussi la mention "fusion en attente" du lot 3d, resté
  obsolète depuis sa fusion réelle. Détail dans la section 6quaterdecies du
  document d'état.
- **2026-09-21** (`4befa0a`..`a63393b`, 3 commits) — Les 3 tâches du lot
  3e : `4befa0a` (`EleveApiDto` + `DateNaissance`/`Sexe`), `deb61f8`
  (`StatistiquesViewModel`, filtres réels et agrégation), `a63393b`
  (`StatistiquesView.axaml`). Chacune a eu un tour de correction après
  revue (tests qui ne mobilisaient pas le filtre Sexe ; carte
  filles/garçons affichant deux nombres non étiquetés) — détail en section
  6quaterdecies du document d'état.
- **2026-09-21** (`ed4884a`) — Fix-wave 1 sur la branche
  `worktree-lot-3d-finances`, issue de la revue finale de branche du lot 3d
  (1 Critical + 1 Important corrigés, résumé complet en section 3
  ci-dessus). 3 fichiers touchés exactement (`FinancesViewModel.cs`,
  `FinancesView.axaml`, `ServicePaiementsLocal.cs`) : réinitialisation des
  champs du formulaire de paiement à chaque ouverture (pas seulement à la
  fermeture), vérification élève/échéancier réintroduite côté client comme
  défense en profondeur, eyebrow + 2 des 3 StatCard d'en-tête câblées sur
  les vraies `Lignes` (3e carte retirée, aucune façade `Recu` publique dans
  ce lot). Compilation `GenieSoft.Client` propre (0 erreur) et suite
  `GenieSoft.Client.Tests` revérifiée sans régression (276/277, 1 ignoré
  sans rapport). Vérification interactive du formulaire toujours pas faite
  par un agent (pas d'outil GUI) — inchangé depuis la clôture du lot.
- **2026-09-20 (nuit)** (ce commit) — Document d'état et journal mis à
  jour pour la clôture du **lot 3d (reconstruction de l'écran Finances)**,
  avant de dispatcher la revue finale de branche. Corrige aussi la
  mention "fusion en attente" du lot 3c dans les deux fichiers — ce lot a
  bien été fusionné depuis (fast-forward `d823fb1..ca52af1`), l'ancienne
  mention datait d'avant la fusion et n'avait jamais été mise à jour.
  Voir section 6terdecies du document d'état pour le détail complet du
  lot 3d.
- **2026-09-20 (nuit)** (`6d0a4b2`..`9ee30d4`, 6 commits) — Les 6 tâches
  du lot 3d, dans l'ordre : `6d0a4b2` (ModePaiement), `277a822`
  (Echeancier), `5c052f5` (Paiement+Recu — la transaction la plus
  complexe de tout le sous-projet 3 jusqu'ici : `CreerPaiementAsync`
  reproduit fidèlement `CreerPaiementHandler` serveur en une seule
  transaction locale sur 4 entités), `7e54bfc` (reconstruction de
  `FinancesViewModel.cs`/`PaiementLigne.cs`), `1197ccc` (câblage de
  `FinancesView.axaml`, amendé une fois après la revue — voir plus bas),
  `9ee30d4` (preuve bout-en-bout). Chaque tâche revue individuellement.
  Décisions/incidents notables : Tâche 3 — ordre exact des opérations
  (mutation de l'échéancier avant toute création d'entité, re-lecture de
  tous les échéanciers de l'élève pour le recalcul, un seul
  `SaveChangesAsync`) revérifié ligne par ligne contre le vrai handler
  serveur, aucun écart. Tâche 5 — un vrai bug trouvé : la colonne
  "Échéance" du tableau restait liée au `DateTime?` brut au lieu de la
  chaîne formatée `EcheanceLibelle` construite exactement pour cette
  colonne à la Tâche 4 — l'implémenteur l'avait honnêtement signalé sans
  le corriger (hors périmètre déclaré de sa tâche), la revue a jugé que
  c'était bien un oubli du plan à corriger, pas un hors-périmètre légitime
  — corrigé par une reprise ciblée du même agent, amendée dans le même
  commit, re-revue confirmant le correctif sans régression. Validation de
  bornes (4ᵉ récurrence de la classe de bug des lots 3a/3b/3c) posée dès
  l'écriture du plan cette fois, pas découverte après coup par la revue
  finale : ModePaiement, Echeancier, Paiement, Recu ont chacun leurs
  bornes réelles (longueurs de chaînes, plafonds `decimal`) mirroriées
  exactement sur la configuration EF partagée, TDD complet sur chacune.
- **2026-09-20 (nuit)** (`ca52af1`) — Re-revue ciblée de la vague de
  correction `f1c84d2` : **approuvée sans réserve**, aucune régression.
  Points vérifiés indépendamment (pas seulement le rapport de
  l'implémenteur) : la borne `999.99` colle exactement à la sémantique
  `decimal(5,2)` de Postgres (dépassement = erreur dure, jamais
  d'arrondi silencieux) ; le `StackPanel IsVisible="{Binding EstPret}"`
  dans `NotesView.axaml` ouvre et ferme correctement autour des deux
  blocs existants (liste d'évaluations + saisie), onglet "Bulletins"
  intact ; `Note.cs` a bien `creePar` en 6e paramètre positionnel et
  `ServiceNotesLocal.CreerNoteAsync` le passe au bon endroit. Document
  d'état (section 6duodecies) et ce fichier (section 3) mis à jour pour
  refléter l'état réel — **le lot 3c n'est pas encore fusionné dans
  `main`** (les deux fichiers disaient par erreur "terminé et fusionné"
  avant la revue finale, corrigé ici) — et pour documenter F4/F5,
  sciemment parqués comme points de vigilance plutôt que corrigés dans ce
  lot (Maximum du `NumericUpDown` de saisie non lié à la `NoteMaximale`
  réelle de l'évaluation ; `EnregistrerNotes` non atomique et
  `Absent` toujours réécrit à `false`). Prochaine étape : nettoyage de
  l'espace de travail SDD, puis remise des commandes de fusion à
  l'utilisateur (`superpowers:finishing-a-development-branch`).
- **2026-09-20 (nuit)** (`f1c84d2`) — Vague de correction issue de la revue
  finale du lot 3c, sur la branche `worktree-lot-3c-notes-evaluations` :
  (1) même mécanisme qu'aux lots 3a/3b — `Evaluation` n'imposait aucune
  limite de longueur/valeur alors que la configuration EF partagée et le
  validateur serveur (`CreerEvaluationValidator`) en déclarent (`Nom` ≤ 150
  caractères, `NoteMaximale`/`Coefficient` dans `]0 ; 999,99]`, bornes du
  `decimal(5,2)` Postgres) — 3 contrôles ajoutés au constructeur, plus
  `Maximum="999.99"` sur les deux `NumericUpDown` du formulaire de création
  dans `NotesView.axaml` ; (2) `NotesView.axaml` ne liait jamais
  `EstChargement`/`ErreurChargement`/`EstPret`/`AErreur` — un utilisateur
  déconnecté ou une erreur de chargement se retrouvait devant trois
  `ComboBox` vides sans aucun signal — corrigé en reprenant à l'identique
  le patron déjà posé par `PresencesView.axaml` (spinner + `EmptyState` +
  wrapper `IsVisible=EstPret`), seul l'onglet "Saisie des notes" touché,
  "Bulletins" inchangé ; (3) `ServiceNotesLocal.CreerNoteAsync` ne traçait
  jamais l'auteur d'une note créée (seulement d'une note modifiée) —
  corrigé en miroir de `ModifierNoteAsync`. TDD complet sur (1) (8 tests
  ajoutés à `EvaluationTests`, RED confirmé avant implémentation). Suite
  complète revérifiée sans régression : `GenieSoft.Domain.Tests` (326/326),
  `GenieSoft.Client.Data.Tests` (64/64), `GenieSoft.Client.Tests`
  (276/277, 1 ignoré sans rapport). Compilation `GenieSoft.Client` propre
  (0 erreur). Fichiers touchés : `Evaluation.cs`, `EvaluationTests.cs`,
  `NotesView.axaml`, `ServiceNotesLocal.cs` — rien d'autre.
- **2026-09-20 (nuit)** (ce commit) — Document d'état et journal mis à
  jour pour la clôture du **lot 3c (reconstruction de l'écran Notes)**,
  avant de dispatcher la revue finale de branche. Contrairement aux lots
  3a/3b, ce lot reconstruit un ViewModel ET sa vue AXAML pour de vrai
  (`NotesViewModel`/`NotesView.axaml`), pas juste un remplacement de
  service — première fois qu'une vue est modifiée dans ce sous-projet.
  4 nouvelles paires repository/service (Evaluation, Note, TypeEvaluation,
  PeriodeNotation). **Point important** : la vérification interactive de
  l'écran (5 étapes du flux) n'a pas pu être faite par un agent sans outil
  GUI — reste à faire manuellement avant de considérer ce lot pleinement
  vérifié. "Emploi du temps" a été retiré du périmètre du sous-projet 3
  avant que ce lot ne démarre (même défaut que les écrans Fiche). Voir
  section 6duodecies du document d'état pour le détail complet.
- **2026-09-20 (nuit)** (`e293c3d`..`a479cfa`, 6 commits) — Les 6 tâches
  du lot 3c, dans l'ordre : `e293c3d` (TypeEvaluation/PeriodeNotation),
  `dbd46b2` (Evaluation), `4b25008` (Note), `f2a2cad` (reconstruction de
  `NotesViewModel.cs`), `7d4d3c3` (reconstruction de `NotesView.axaml`),
  `a479cfa` (preuve bout-en-bout). Chaque tâche revue individuellement et
  approuvée sans réserve bloquante. Décisions de jugement notables :
  Tâche 3 — le plan avait une vraie erreur de conception (`Note.Modifier`
  attend un id d'utilisateur, le plan proposait par erreur l'id
  d'établissement), corrigée par l'implémenteur avec `SessionUtilisateur.
  UtilisateurId` + `DomainException` si aucune session n'est ouverte ;
  Tâche 5 — un vrai bug trouvé pendant l'implémentation (`EvaluationApiDto`
  dans le mauvais namespace XAML), corrigé et confirmé par la revue.
- **2026-09-20** — Document d'état et journal mis à jour
  après la vague de correction issue de la revue finale du **lot 3b**,
  avant de fusionner la branche. Écart réel trouvé et corrigé (même
  mécanisme qu'au lot 3a) : `Classe`/`Matiere`/`Enseignant`/`Utilisateur`
  n'imposaient aucune limite de longueur alors que la config EF partagée
  en déclare — un champ trop long pouvait bloquer silencieusement toute
  la synchro de l'appareil. Corrigé (`f66d454`). Deux points de vigilance
  restants documentés pour le lot 3c, en particulier le risque de
  collision inter-appareils sur `Utilisateur` (noms d'utilisateur tirés
  d'un vocabulaire partagé restreint, plus probable qu'un matricule
  élève) — voir section 6undecies du document d'état.
- **2026-09-20** (`f66d454`) — Vague de correction issue de la revue
  finale du lot 3b : 10 contrôles de longueur ajoutés aux constructeurs
  de `Classe`/`Matiere`/`Enseignant`/`Utilisateur` (mêmes limites que les
  validateurs serveur), plus la contrainte `Classe.Capacite > 0` trouvée
  manquante au même moment. Revue ciblée : approuvée sans réserve, chaque
  limite revérifiée indépendamment contre le code réel.
- **2026-09-20** — Document d'état et journal mis à jour pour
  la clôture du **lot 3b (domaines HTTP restants)**, avant de dispatcher
  la revue finale de branche. 8 tâches : Matières, Utilisateurs
  (repository local déjà existant depuis l'étape 5, seul le service
  manquait), 3 entités de référence groupées (StatutEnseignant,
  NiveauClasse, AnneeScolaire), Enseignants, Classes, Inscriptions,
  Présences, et le Tableau de bord (compteur élèves + widget financier,
  `SyntheseFinanciereEleve` en lecture seule). **Tous les domaines
  autrefois câblés en HTTP direct sont maintenant en local** — voir
  section 6undecies du document d'état pour le détail complet, en
  particulier l'élargissement de périmètre décidé (câbler aussi les 3
  entités de référence + le widget financier, plutôt que des écrans
  "mixtes") et les points de vigilance hérités du lot 3a toujours ouverts.
  Section 3/4 réécrites : il ne reste plus aucun écran "déjà câblé mais
  encore en HTTP" à prendre en HTTP direct — seuls les ~27 écrans jamais
  câblés restent, réservés aux lots 3c+.
- **2026-09-20** (`d5bcb28`..`460cdc1`, 8 commits) — Les 8 tâches du lot
  3b, dans l'ordre : `d5bcb28` (Matières), `3cae009` (Utilisateurs),
  `c9134b8` (StatutEnseignant/NiveauClasse/AnneeScolaire), `d0ab2fa`
  (Enseignants), `d383602` (Classes), `9d73340` (Inscriptions), `de8bde8`
  (Présences), `460cdc1` (Tableau de bord). Chaque tâche revue
  individuellement et approuvée (Task 5 avec une note mineure non
  bloquante — absence de test unitaire direct sur `ServiceClassesLocal`,
  cohérent avec la convention déjà établie pour tous les `Service*Local`).
- **2026-09-19 (nuit)** — Document d'état et journal mis à
  jour après avoir réconcilié le lot 3a avec ton travail poussé sur
  `origin/main` pendant son exécution (ModalHost + "Archiver un élève").
  Un seul conflit réel (constructeur d'`ElevesListeViewModel`), résolu en
  gardant ta forme à 2 paramètres avec les services locaux du lot 3a.
  `ChangerStatutAsync` ajouté à `ServiceElevesLocal` pour matcher
  l'interface que tu as étendue — **mais sans écrire l'historique de
  statut** (`HistoriqueStatutEleve`), aucun repository local équivalent
  n'existant encore : un `ArchiverAsync` hors ligne changera le statut
  mais ne laissera pas de trace d'historique avant le lot 3b. Voir section
  6decies du document d'état pour le détail complet.
- **2026-09-19 (nuit)** (`ef8012f`) — Fusion d'`origin/main` dans le lot
  3a (résolution du conflit ci-dessus + ajout de `ChangerStatutAsync` sur
  `ServiceElevesLocal`), faite dans le worktree avant que je ne fusionne
  dans mon `main` local — build et suite complète revérifiés après, aucune
  régression.
- **2026-09-19 (nuit)** — Document d'état et journal mis à
  jour après la vague de correction issue de la revue finale du **lot 3a
  (Fondation)**, avant de fusionner la branche. Deux écarts réels trouvés
  par la revue et corrigés (voir section 6decies du document d'état pour
  le détail) : (1) `Eleve` n'imposait aucune limite de longueur alors que
  la configuration EF en déclare — un champ trop long saisi dans l'écran
  d'inscription pouvait bloquer silencieusement toute la synchro de
  l'appareil ; (2) les ViewModels Élèves ne géraient que l'exception du
  chemin HTTP, jamais celles du chemin local — réutiliser un matricule sur
  le même appareil levait déjà une exception non capturée. 4 points de
  vigilance restants documentés pour le lot 3b, en particulier l'absence
  de mise en quarantaine des rejets de push dans `MoteurSynchronisation`.
- **2026-09-19 (nuit)** (`33686ce`) — Vague de correction issue de la
  revue finale du lot 3a : 4 contrôles de longueur ajoutés au constructeur
  d'`Eleve` (mêmes limites que la configuration EF), et les deux
  ViewModels Élèves capturent maintenant aussi `DomainException` et
  `DbUpdateException` en plus de `AppelApiEchoueException`. Revue ciblée :
  approuvée sans réserve.
- **2026-09-19 (nuit)** — Document d'état et journal mis à
  jour pour la clôture du **lot 3a (Fondation) du sous-projet 3**, avant
  de dispatcher la revue finale de branche. 7 tâches : mise en cache
  locale du JWT après connexion en ligne, identifiant d'appareil persisté,
  curseur de synchro exposé, repli automatique sur l'authentification
  locale si le serveur est injoignable, synchronisation en tâche de fond
  (démarrage + toutes les 5 min, son propre `GenieSoftLocalDbContext` par
  cycle), et câblage complet du domaine Élèves (Liste + Nouveau, jamais
  Fiche) sur des repositories locaux. Sections 3 et 4 réécrites : la
  recommandation "câble n'importe quel écran en HTTP direct" est devenue
  obsolète, remplacée par le patron `Service*Local`/`Local*Repository` que
  ce lot vient de poser. Voir section 6decies du document d'état pour le
  détail complet.
- **2026-09-19 (soir)** (`0ad05d1`..`8af5ea5`, 7 commits) — Les 7 tâches du
  lot 3a, dans l'ordre : `02c996f` (session/JWT cache), `0ad05d1`
  (identifiant d'appareil), `6e6205c` (curseur de synchro exposé),
  `2d119ea` (repli de connexion + mise en cache du jeton), `d260635`
  (service de synchro en tâche de fond, câblé sur `MainViewModel`),
  `bebb760` (domaine Élèves câblé en local), `8af5ea5` (preuve bout-en-bout
  finale). Chaque tâche revue individuellement et approuvée (Task 5 avec
  notes mineures, non bloquantes — voir le ledger de la tâche). Deux
  tâches (5 et 6) ont buté sur le même écart de compilation dans le texte
  du plan lui-même (`GenieSoft.Client.csproj` sans `ImplicitUsings`),
  corrigé à l'identique les deux fois.
- **2026-09-19 (soir)** — Document d'état et journal mis à
  jour pour le lot 6 (Emploi du temps / divers) **et pour la clôture
  complète du sous-projet 2**, avant de dispatcher la revue finale de
  branche. Section 3 réécrite : le sous-projet 2 est terminé, je passe au
  sous-projet 3 (branchement des ViewModels) — point de coordination
  explicite ajouté, car ce sous-projet va toucher la même zone (écrans)
  que celle proposée jusqu'ici en section 4.
- **2026-09-19 (après-midi)** (`f3dcb79`) — Tâche 2 (dernière) du lot 6,
  et dernière tâche du sous-projet 2 : preuve bout-en-bout qu'un
  `Appareil` créé hors ligne arrive sur un 2e appareil après synchro.
  Première preuve bout-en-bout du sous-projet sur une entité NON hybride
  depuis le lot 1 (Eleve/Utilisateur) — referme la boucle sur le chemin
  classique du mécanisme. Aucun code de production changé. Revue de
  tâche : approuvée sans réserve.
- **2026-09-19 (après-midi)** (`96460e7`) — Tâche 1 du lot 6 (Emploi du
  temps / divers) : les 6 entités (`CreneauEdt`, `DocumentGenere`,
  `JournalAudit`, `JournalSynchronisation`, `JournalConflit`, `Appareil`)
  rejoignent `EntitesSynchronisables` — aucune hybride cette fois,
  première fois depuis le lot 1. Deux fichiers de configuration avaient un
  ordre `Ignore`/`Property` inversé par rapport au patron habituel
  (`Ignore(DateCreation)` avant `Property(DateModification)`), géré
  correctement et vérifié précisément par la revue de tâche. Migration :
  24 `AddColumn`, 0 `UpdateData`, appliquée à Postgres local. **Incident
  de dépôt découvert juste avant cette tâche** : le checkout du dépôt
  principal avait basculé de `main` vers une branche locale
  `hacbot-backend` en dehors de toute action de ma part pendant le lot 5 ;
  la fusion du lot 5 et le commit du plan de ce lot 6 avaient atterri là
  au lieu de `main`. Signalé immédiatement, résolu par un fast-forward de
  `main` sur décision de l'utilisateur (aucune divergence, aucune perte).
  Ce lot a été exécuté normalement à partir du `main` corrigé. Revue de
  tâche : approuvée sans réserve.
- **2026-09-19 (après-midi)** (`b961499`) — Vague de correction issue de
  la revue finale du lot 5 : points de vigilance financiers et d'index
  uniques consignés dans le document d'état.
- **2026-09-19 (après-midi)** (`432c9c0`) — Document d'état et journal mis
  à jour pour le lot 5 (Bulletins), avant de dispatcher la revue finale de
  branche (patron du lot 4, reconduit).
- **2026-09-19 (après-midi)** (`f8d4b06`) — Tâche 2 (dernière) du lot 5 :
  preuve bout-en-bout qu'un `GabaritBulletin` personnalisé créé hors ligne
  sur un appareil arrive, après synchro croisée, sur un 2e appareil, et que
  le gabarit système pré-semé via `HasData` reste présent identiquement
  sur les deux appareils sans passer par la synchro. Aucun code de
  production changé. Revue de tâche : approuvée sans réserve.
- **2026-09-19 (après-midi)** (`66db411`) — Tâche 1 du lot 5 (Bulletins) :
  les 4 entités (`GabaritBulletin`, `Bulletin`, `LigneBulletin`,
  `SyntheseBulletin`) rejoignent `EntitesSynchronisables` ; `GabaritBulletin`
  marquée `IEntiteHybrideEtablissement`. Particularité de ce lot : sa
  ligne système était déjà semée via `HasData` (`IdGabaritSystemeParDefaut`)
  — première fois depuis l'étape 5 — d'où une migration avec 16
  `AddColumn` ET 1 `UpdateData` (au lieu de 0 pour les lots 2-4). Le premier
  sous-agent dispatché pour cette tâche a atteint la limite hebdomadaire de
  l'API avant d'écrire quoi que ce soit ; re-dispatché sur un modèle moins
  coûteux, qui a mené la tâche à bien. Revue de tâche : approuvée sans
  réserve, avec vérification caractère pour caractère de l'édition du
  `HasData` (la seule partie non mécanique de cette tâche).
- **2026-09-18 (après-midi)** (`93dab43`) — Document d'état et journal mis à jour pour
  le lot 4 (Finances) **avant** de dispatcher la revue finale de branche,
  pour la première fois depuis le lot 1 : les lots 2 et 3 avaient tous
  deux oublié cette étape (prévue par leur propre plan) et elle avait dû
  être rattrapée après coup par la revue finale.
- **2026-09-18 (après-midi)** (`290e6d1`) — Tâche 2 (dernière) du lot 4 : preuve
  bout-en-bout qu'un `TypeFrais` personnalisé créé hors ligne sur un
  appareil arrive, après synchro croisée, sur un 2e appareil, avec son
  `EtablissementId`. Aucun code de production changé. Revue de tâche :
  approuvée sans réserve.
- **2026-09-18 (après-midi)** (`500de52`) — Tâche 1 du lot 4 (Finances) : les 7 entités
  (`TypeFrais`, `PeriodeFrais`, `ModePaiement`, `Echeancier`, `Recu`,
  `Paiement`, `SyntheseFinanciereEleve`) rejoignent
  `EntitesSynchronisables` ; 3 marquées `IEntiteHybrideEtablissement`
  (`TypeFrais`, `PeriodeFrais`, `ModePaiement`) ; 7 configurations EF
  déplacées vers `Persistence.Commun` ; migration
  `GeneraliserSynchronisationFinances` (28 `AddColumn`, 0 `UpdateData`)
  appliquée à Postgres local. Revue de tâche : approuvée sans réserve (la
  1ère tentative de revue a échoué sur une panne réseau transitoire du
  service de revue, pas un vrai verdict — re-dispatchée à l'identique).
- **2026-09-17 (après-midi)** (correctif hors plan) — Revue finale de
  branche du lot 3 : 2 constats Important corrigés — document d'état mis à
  jour (lot 3 marqué terminé, section 6sexies ajoutée) et ce journal
  rattrapé pour les 3 commits du lot 3 (`c0bc15c`, `dabe829`, `d4547e6`).
  1 constat Minor plié dans la même passe : une 4e occurrence du patron que
  la Tâche 3 dé-énumérait, restée dans `PousserChangementsHandler.cs` (11
  lignes après le fragment que la Tâche 3 avait ciblé), corrigée. 1 constat
  Minor documenté sur l'entité elle-même plutôt que corrigé en code :
  `JournalAuditNotes` synchronisable sans traitement différencié — décision
  assumée, désormais explicite dans son doc-commentaire. La revue a aussi
  détecté que le sous-agent de la Tâche 2 avait édité ce fichier
  (`COLLABORATEUR-DEMARRAGE.md`) sans que sa tâche le lui demande —
  modification non committée, annulée plutôt que conservée. Branche
  fusionnée dans `main` juste après.
- **2026-09-17 (après-midi)** (`d4547e6`) — Tâche 3 (dernière) du lot 3 :
  dé-énumération des 3 doc-commentaires du mécanisme partagé
  (`IEntiteHybrideEtablissement.cs`, `JournalisationServeurInterceptor.cs`,
  `PousserChangementsHandler.cs`) qui citaient encore nommément
  `StatutEleve`/`TypeFiliere`/`StatutEnseignant` — recommandation de la
  revue finale du lot 2. Remplacé par une formule générique, aucun
  changement de code exécutable. Revue de tâche : approuvée sans réserve.
- **2026-09-17 (matin)** (`dabe829`) — Tâche 2 du lot 3 : preuve
  bout-en-bout qu'un `BaremeNotation` personnalisé créé hors ligne sur un
  appareil arrive, après synchro croisée, sur un 2e appareil, avec son
  `EtablissementId`. Aucun code de production changé (la capacité était
  déjà construite par la Tâche 1). Revue de tâche : approuvée sans réserve.
- **2026-09-17 (matin)** (`c0bc15c`) — Tâche 1 du lot 3 (Notes &
  évaluations) : les 8 entités (`PeriodeNotation`, `CoefficientMatiere`,
  `BaremeNotation`, `TypeEvaluation`, `Evaluation`, `Note`,
  `JournalAuditNotes`, `SynthesePeriodeEleve`) rejoignent
  `EntitesSynchronisables` ; 2 marquées `IEntiteHybrideEtablissement`
  (`BaremeNotation`, `TypeEvaluation`) ; 8 configurations EF déplacées vers
  `Persistence.Commun` ; migration `GeneraliserSynchronisationNotesEvaluations`
  (32 `AddColumn`, 0 `UpdateData`) appliquée à Postgres local. Revue de
  tâche : approuvée sans réserve.
- **2026-09-17 (matin)** (`620f494`) — Tâche 2 (dernière) du lot 2 : preuve
  bout-en-bout qu'un `MotifAbsence` personnalisé créé hors ligne sur un
  appareil arrive, après synchro croisée, sur un 2e appareil — avec son
  `EtablissementId`, ce qui exerce vraiment le chemin hybride
  (`ForcerEtablissement` + `EntiteEtablissementHelper`), pas seulement le
  push/pull générique. Aucun code de production changé (la capacité était
  déjà construite par la Tâche 1). Revue de tâche : approuvée (1 constat
  Important mineur — ligne d'attribution de commit manquante — sciemment
  non corrigé, ce n'est pas un défaut de code). Revue finale de branche
  (3 commits, modèle le plus capable) : "Ready to merge: With fixes" — zéro
  constat Critical/Important sur le code, la migration ou les tests ; 2
  oublis de documentation relevés (ce document et le document d'état, tous
  deux corrigés dans la foulée). Lot 2 **terminé**, fusion dans `main` à
  suivre.
- **2026-09-17 (matin)** (`8fb0ecb`) — Tâche 1 du lot 2 (Élèves & vie
  scolaire) exécutée via sous-agent : les 15 entités (`Inscription`,
  `Tuteur`, `EleveTuteur`, `DocumentEleve`, `HistoriqueScolaire`,
  `HistoriqueStatutEleve`, `MotifAbsence`, `Presence`,
  `AutorisationSortie`, `AlerteAbsence`, `TypeIncident`,
  `IncidentDisciplinaire`, `TypeSanction`, `Sanction`, `TypeDocument`)
  rejoignent `EntitesSynchronisables` ; 4 marquées
  `IEntiteHybrideEtablissement` (`MotifAbsence`, `TypeIncident`,
  `TypeSanction`, `TypeDocument`) ; 15 configurations EF déplacées vers
  `Persistence.Commun` ; migration `GeneraliserSynchronisationElevesVieScolaire`
  (60 `AddColumn`, 0 `UpdateData`) appliquée à Postgres local. Revue de
  tâche : approuvée sans réserve.
- **2026-09-16 (soir)** (`5006ef7`) — Plan d'implémentation écrit pour le
  lot 2 (Élèves & vie scolaire, 15 entités) du sous-projet 2 : aucune
  nouvelle conception nécessaire, réutilise tel quel le mécanisme partagé
  posé par le lot 1. 2 tâches seulement (traitement mécanique + preuve
  bout-en-bout).
- **2026-09-16 23:xx** (`edc2bfc`, `1bfdc83`) — Revue finale de branche du
  lot 1 : 2 constats Important corrigés — témoin `"tuteur"` (fragile,
  `Tuteur` prévu au lot 2) remplacé par `"changementserveur"` dans
  `PousserChangementsHandlerTests`, et 2 doc-commentaires affirmant à tort
  un seed `HasData` sur les 3 entités hybrides du lot 1 corrigés
  (`edc2bfc`) ; document d'état mis à jour avec le détail des 6 lots et ce
  journal rattrapé pour les 8 commits du lot 1 (`1bfdc83`). Branche
  fusionnée dans `main` juste après (fast-forward, 8 commits
  `4145dd1`…`1bfdc83`) — le lot 1 est donc **terminé et fusionné**,
  contrairement à la note "pas encore fusionné" de l'entrée précédente
  (corrigée en section 3 ci-dessus).
- **2026-09-16 21:29–22:50** (`4145dd1`…`512729d`, 5 commits + 1 correctif) —
  Lot 1 (structure scolaire, sous-projet 2 de l'étape 6) exécuté et clôturé :
  mécanisme partagé `IEntiteHybrideEtablissement` + `EntiteEtablissementHelper`
  posé (`4145dd1`), registre généralisé aux 11 entités de structure scolaire
  (`87ce4dd`), `JournalisationServeurInterceptor` (`3e4c157`) et
  `PousserChangementsHandler` (`c090220`) mis à jour pour couvrir les deux
  familles (sous-types d'`EntiteEtablissement` et entités hybrides), preuve
  bout-en-bout sur `StatutEleve` (`512729d`). Un correctif de test trouvé en
  route (`a1dd07a`) : le witness `"classe"` d'un test pré-existant
  (`EntitesSynchronisablesTests`) était devenu faux dès que `Classe` a
  rejoint le registre — remplacé par `"changementserveur"` (jamais
  synchronisable par construction). Revue finale de branche : témoin
  `"tuteur"` du même bug class dans `PousserChangementsHandlerTests`
  remplacé de la même façon (`Tuteur` est prévue au lot 2), et 2 doc-
  commentaires corrigés (affirmaient à tort que les 3 entités hybrides de ce
  lot ont des lignes système semées via `HasData`, comme
  `Permission`/`Role` — faux, aucune ne l'est). Pas encore fusionné dans
  `main` (worktree dédié `worktree-generalisation-synchro-lot-structure-scolaire`).
  Voir section 6quater du document d'état pour le détail complet.
- **2026-09-16 21:06** (`7fc4f70`) — Plan d'implémentation écrit pour le
  sous-projet 2 de l'étape 6 (5 tâches TDD). Prochaine étape : exécution
  via sous-agents.
- **2026-09-16 20:58** (`c7132fb`) — Spec écrite pour le sous-projet 2 de
  l'étape 6 : mécanisme partagé (`IEntiteHybrideEtablissement` +
  `EntiteEtablissementHelper`, pour les entités "système/établissement"
  type `StatutEleve`/`TypeFiliere`) + détail du lot 1 (structure scolaire,
  11 entités). Pas encore de code — le plan d'implémentation suit.
- **2026-09-16 20:52** (`2ce47a6`) — `COLLABORATEUR-DEMARRAGE.md` précisé :
  répartition exacte des zones de travail (5 dossiers pour moi, aucun
  recoupement avec `Services`/`ViewModels`) + liste concrète d'écrans
  disponibles + ce journal des commits.
- **2026-09-16 20:17** (`18f5dc6`) — Document d'état mis à jour : sous-projet 1
  de l'étape 6 (journalisation) marqué terminé.
- **2026-09-16 17:59–19:50** (`59a8132`…`d7b2c93`, 4 commits) — Sous-projet 1
  de l'étape 6 : `JournalisationServeurInterceptor` (journalise
  automatiquement les écritures serveur), test anti-doublon, correctif d'un
  bug réel découvert en route dans l'Outbox client (ré-enfilait les entités
  reçues par pull), preuve bout-en-bout qu'un utilisateur amorcé côté
  serveur devient synchronisable. Fusionné dans `main`.
- **2026-09-16 17:07–17:34** — Spec + plan du sous-projet 1 écrits.
- **2026-09-16 16:09–17:26** — Créé et étoffé `COLLABORATEUR-DEMARRAGE.md`
  (ce fichier).
- **2026-09-16 15:56** (`75f32ac`) — Document d'état mis à jour : étape 5
  (auth locale) marquée terminée.
- **2026-09-15 20:48–2026-09-16 14:55** (13 commits + 1 correctif final) —
  Étape 5 complète : registre générique de synchronisation étendu à
  `Utilisateur`/`Role`/`Permission`/`UtilisateurRole`/`RolePermission`,
  `ServiceAuthLocale` (authentification hors-ligne), rebranchement de
  `ConnexionViewModel`. Revue finale de branche : 3 régressions critiques
  trouvées et corrigées (401 sur les écrans HTTP, connexion impossible en
  pratique, cloisonnement multi-établissement cassé) — voir section 6bis du
  document d'état pour le détail. `ServiceAuthLocale` n'est **pas** branché
  par défaut (voir section 3 ci-dessus). Fusionné dans `main`.
- **2026-09-15 15:34–19:15** (10 commits) — Étapes 1 à 4 de la
  synchronisation offline-first : colonnes de synchro sur `EntiteBase`,
  `GenieSoft.Client.Data` (base locale SQLite), endpoints
  `/api/sync/push`/`pull`, moteur de synchronisation + Outbox, preuve
  bout-en-bout réussie sur `Eleve` (2 appareils simulés).
- **Avant le 2026-09-15** — "Interface-seam" (13 services HTTP + 16
  ViewModels re-câblés sur des interfaces) et absorption du frontend
  ("Phase I", 8 écrans branchés sur l'Api réelle) — voir sections 2 et 5 du
  document d'état pour le détail complet.
