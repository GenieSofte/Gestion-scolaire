# PROGRESSION — Phase 2 (implémentation en boucle autonome)

> Tenu à jour après chaque module/lot, conformément au §7.1 de `PROMPT_Gestion_Scolaire.md`.
> Permet de reprendre exactement où la boucle s'est arrêtée si la session est interrompue.
> Branche de travail : `integration/fusion-2026-09-22`.

**Validation de la Phase 1** : reçue le 2026-10-19 (« oui je valide »), sans ajustement sur le contenu de `PLAN/RECOMMANDATIONS.md`.

---

## Point 3.2 — Matrice des autorisations : généraliser GardeDroits aux services locaux

Travail découpé en lots par domaine (patron mécanique mais volumineux — ~17 services + la revalidation serveur au push générique). Voir les plans détaillés dans `docs/superpowers/plans/`.

### Lot 1 — Finances (Échéanciers, Dépenses, Catégories de dépense, Modes de paiement) — ✅ Terminé (2026-10-19)

**Plan** : `docs/superpowers/plans/2026-10-19-gardedroits-services-locaux-lot1-finances.md`

**Fait** :
- `CodesPermission.cs` : ajout de `EcheancierModifier`, `DepenseCreer`, `DepenseAnnuler`, `CategorieDepenseCreer`, `CategorieDepenseArchiver`, `ModePaiementCreer`, `ModePaiementArchiver` (codes copiés des `[RequierPermission]` déjà posés côté serveur).
- `ServiceEcheanciersLocal`, `ServiceDepensesLocal`, `ServiceCategoriesDepenseLocal`, `ServiceModesPaiementLocal` : `GardeDroits.Exiger(...)` posé en première ligne de chacune des 8 méthodes mutantes (Créer/Modifier/Archiver/Annuler), avant toute ouverture de contexte SQLite.
- 8 nouveaux tests « sans la permission → refus » (un par méthode), dans 4 nouveaux fichiers sous `src/GenieSoft.Client/GenieSoft.Client.Tests/Services/`.

**Tests** : suite complète `GenieSoft.Client.Tests` verte — 2063/2064 (1 ignoré, pré-existant, sans rapport) — aucune régression.

**Commits** (branche `integration/fusion-2026-09-22`) :
- `c654485` — constantes CodesPermission
- `578e946` — ServiceEcheanciersLocal
- `cef6d3b` — ServiceDepensesLocal
- `5681b9b` — ServiceCategoriesDepenseLocal
- `8be300a` — ServiceModesPaiementLocal
- `63b507d` — docs : plan d'implémentation du lot

**Écarts par rapport au plan validé** : aucun.

**Non poussé vers `origin`** : décision explicite de l'utilisateur (2026-10-19) de rester en local pour l'instant — la branche `integration/fusion-2026-09-22` locale est en avance de ~49 commits sur `origin/integration/fusion-2026-09-22` (sous-projet 1 sécurité + le correctif de régression de fusion du 2026-10-19 + ce lot).

### Lot 2 — Classes, Matières, Stages — ✅ Terminé (2026-10-19)

**Plan** : `docs/superpowers/plans/2026-10-19-gardedroits-services-locaux-lot2-classes-matieres-stages.md`

**Fait** :
- `CodesPermission.cs` : ajout de `ClasseCreer`, `ClasseModifier`, `MatiereCreer`, `MatiereModifier`, `MatiereArchiver`, `StageCreer`, `StageModifier`, `StageArchiver`.
- `GardeDroits.Exiger(...)` posé en première ligne des 8 méthodes mutantes de `ServiceClassesLocal`, `ServiceMatieresLocal`, `ServiceStagesLocal`.
- 8 nouveaux tests « sans la permission → refus ».
- **Hors périmètre, documenté explicitement** : `Classe` n'a pas de garde `Archiver` (aucune commande Archiver/Réactiver n'existe pour cette entité — Point 7.5 de l'audit, nécessite une commande Application/Api dédiée avant de pouvoir poser un garde client).

**Tests** : suite complète `GenieSoft.Client.Tests` verte — 2071/2072 (1 ignoré, sans rapport).

**Commits** : `48a765e` (constantes), `958edaf` (Classes), `5506087` (Matières), `c47ff8b` (Stages), `5d2dc2e` (plan).

**Écarts** : aucun.

### Lot 3 — Emploi du temps (`ServiceCreneauxEdtLocal`) — ✅ Terminé (2026-10-19)

**Bug serveur découvert et corrigé en préalable** : la permission `creneau_edt.archiver` était référencée par `[RequierPermission(...)]` sur `CreneauxEdtController` depuis sa création, mais n'avait **aucune entrée seedée** dans `PermissionConfiguration.cs`/`RolePermissionConfiguration.cs` — elle n'était accordée à AUCUN rôle, pas même Administrateur. Archiver un créneau était donc déjà impossible pour tout le monde côté Api, silencieusement. Corrigé : permission ajoutée (id `...164`) et accordée à Administrateur (**en dernière position** du tableau — jamais insérée au milieu, car l'index de chaque élément dérive le Guid de sa ligne `role_permission`, un insert au milieu aurait décalé tous les index suivants et régénéré leurs Guids). Migration générée deux fois (`dotnet ef migrations add AjoutPermissionArchiverCreneauEdt`, Infrastructure/Postgres + Client.Data/SQLite), patron déjà suivi par `AjoutPermissionArchiverModePaiement`.

**Fait ensuite** : 3 constantes `CodesPermission` (`CreneauEdtCreer/Modifier/Archiver`), `GardeDroits.Exiger` sur les 3 méthodes mutantes de `ServiceCreneauxEdtLocal`, 3 nouveaux tests, 4 assertions de comptage de migrations EF locales remontées de 16 à 17.

**Tests** : `GenieSoft.Client.Tests` 2074/2075 (1 ignoré), `GenieSoft.Infrastructure.Tests` 55/55, `GenieSoft.Persistence.Commun.Tests` 6/6, `GenieSoft.Client.Data.Tests` (classe migrations) 8/8 — tout vert.

**Commits** : `3811eda` (permission + migrations), `e420b9c` (test de comptage), `ac6240d` (garde client).

**Écarts** : aucun par rapport à l'intention initiale ; le bug serveur découvert n'était pas anticipé dans l'audit mais devait être corrigé pour que le lot ait un sens (sinon le garde client aurait empêché n'importe qui, y compris l'Administrateur, d'archiver un créneau — pire que l'absence actuelle de garde).

### Lots restants (Point 3.2) — ⏳ À faire, dans cet ordre

### Lot 4 — Coefficients matière, Affectations enseignant, Documents générés, Inscriptions — ✅ Terminé (2026-10-19)

**Fait** : 5 constantes `CodesPermission`, `GardeDroits.Exiger` sur les 5 méthodes mutantes (1 par service, sauf Documents générés qui en a 2 : Créer + Supprimer). 5 nouveaux tests.

**Tests** : `GenieSoft.Client.Tests` 2079/2080 (1 ignoré) — aucune régression.

**Commits** : `5d9f6b3` (constantes), `14a1a4b` (CoefficientsMatiere), `76b6269` (AffectationsEnseignants), `fe8afd5` (DocumentsGeneres), `1e62b85` (Inscriptions).

**Écarts** : aucun.

### Lot 5 — Bulletins, Sessions d'examen — ✅ Terminé (2026-10-19)

**Fait** : `BulletinPublier` (constante manquante — `GenererBulletinsAsync` reste délibérément HTTP, documenté dans le code, hors périmètre). `SessionExamenCreer/Transmettre/Convoquer`, `CandidatExamenEnregistrerResultat` : 4 constantes, `GardeDroits.Exiger` sur les 4 méthodes mutantes de `ServiceSessionsExamenLocal`. 5 nouveaux tests.

**Tests** : `GenieSoft.Client.Tests` 2084/2085 (1 ignoré) — aucune régression.

**Commits** : `ae16612` (constantes), `7b2f673` (Bulletins), `57cfb2d` (SessionsExamen).

**Écarts** : aucun.

### Lot 6 — Revalidation serveur au push générique — ✅ Terminé (2026-10-19)

**Fait** : `PousserChangementsCommand` porte désormais `Permissions` (claims JWT, lues par `SyncController` comme `UtilisateurId` l'était déjà). `PousserChangementsHandler` revalide, pour les 14 tables sécurisées côté client dans les lots 1-5, qu'au moins une permission du bon ensemble (OR — "Modification" regroupe Modifier ET Archiver, indistincts au niveau du protocole) est détenue, AVANT d'appliquer le changement. Décision retenue : réutiliser `DomainException` (pas de nouvelle exception/403) — dans le protocole V2 (isolation par élément), elle produit un résultat "Rejete" avec motif lisible dans la Quarantaine, exactement comme les blocages déjà existants sur `appareil`/`utilisateur`/`utilisateurrole`.

**Portée volontairement conservatrice** : seules les (table, opération) dont le chemin client légitime est *connu avec certitude* (lots 1-5) sont couvertes. Les ~19 autres services déjà conformes côté client avant ce chantier (16 pré-existants + les 4 ajoutés par Kader : Eleve/Enseignant/Note/Evaluation) ne sont PAS encore revalidées côté serveur — à faire dans un lot 7 futur, après avoir réaudité précisément leurs permissions Creer/Modifier une à une (même démarche que les lots 1-5).

**Tests** : 5 nouveaux tests sur `PousserChangementsHandlerTests` (refus sans permission, acceptation avec, acceptation avec une seule permission d'un ensemble OR, non-régression explicite sur une table hors périmètre). `GenieSoft.Application.Tests` 483/483, `GenieSoft.Api.Tests` 88/88.

**Commit** : `d73eecb`.

**Point 3.2 de l'audit est maintenant intégralement traité (lots 1 à 6).**

### Lot 7 — Revalidation serveur des tables restantes — ✅ Terminé (2026-10-23, commit `4d1b54a`)

**Fait** : `PousserChangementsHandler` revalide maintenant 20 tables en création et 15 en modification de plus (AnneeScolaire, PeriodeNotation, Filiere, NiveauClasse, TypeEvaluation, StatutEleve, StatutEnseignant, TypeFiliere, TypeFrais, PeriodeFrais, GrilleTarifaire, Tuteur, EleveTuteur, cycles et types d'enseignement actifs, Note, Evaluation, DecisionConseilClasse, AppreciationMatiere, GabaritBulletin, Eleve, Enseignant). Audit table par table dans RAPPORT.md §125, y compris les **effets en cascade** : archiver une année archive ses périodes, archiver un type/une période de frais archive ses tarifs, choisir un modèle de bulletin écrit sur le niveau.

**Volontairement non revalidées** : création d'élève et d'enseignant (aucun chemin local gardé), `enseignantmatiere`, `presence`, `paiement`, `recu`, et les tables qu'aucun service local ne modifie après création.

**Tests** : `PousserChangementsHandlerLot7Tests` (créations par table, modifications par table, cascades, tables non gardées). Quatre anciens tests de `PousserChangementsHandlerTests` reçoivent désormais les permissions qu'ils omettaient.

---

## Point 3.1 — Bug de connexion après création d'utilisateur

### 3.1 (A) — Afficher l'identifiant de connexion au panneau de succès — ✅ Terminé (2026-10-19)

**Fait** : `UtilisateursNouveauViewModel.NomUtilisateurCree` renommé `NomCompletCree` (il n'a jamais porté l'identifiant, malgré son nom) ; nouvelle propriété `IdentifiantCree` + bouton "Copier" dédié dans le panneau de succès. Message du panneau explicite : "Communiquez CES DEUX informations".

**Tests** : `GenieSoft.Client.Tests` 2085/2086 (1 ignoré) — 1 nouveau test (identifiant réellement saisi, pas recalculé depuis le nom), 2 tests existants adaptés au renommage.

**Commit** : `fadfa45`.

**Reste à faire (3.1.B)** : garantir la disponibilité hors-ligne immédiate d'un compte tout juste créé (ou documenter qu'une synchro est nécessaire avant la 1ʳᵉ connexion hors-ligne) — bloqué sur la réponse à la question factuelle Q3 (en ligne/hors-ligne au moment du bug signalé, identifiant exact saisi) pour confirmer que ce mécanisme est bien en cause.

## Point 7.5 — Mécanisme transverse Archiver/Réactiver pour Classe — ✅ Terminé (2026-10-19)

`Classe` n'avait jusqu'ici aucune notion d'archivage, ni côté serveur ni côté client (contrairement à Matière/Stage/NiveauClasse) — le Lot 2 du Point 3.2 avait documenté ce manque comme hors périmètre, faute de commande Application/Api dédiée.

**Fait (Application/Api, commits antérieurs à cette session)** : `ArchiverClasseCommand`/`ReactiverClasseHandler` (réutilisent `EntiteBase.MarquerSupprime`/`Restaurer`), endpoints `DELETE /api/classes/{id}` et `POST /api/classes/{id}/reactiver` (`[RequierPermission("classe.archiver")]`), permission `classe.archiver` seedée et accordée à l'Administrateur (migration dupliquée Infrastructure+Client.Data), revalidée au push générique (satisfait aussi une "Modification"), `ServiceClassesLocal`/`ServiceClasses` exposent `ArchiverClasseAsync`/`ReactiverClasseAsync` avec `GardeDroits.Exiger(CodesPermission.ClasseArchiver, …)` — même permission pour les deux actions (pas de permission "reactiver" séparée, convention du projet). 26 fichiers de test mécaniquement étendus pour satisfaire l'interface `IClasseRepository` élargie.

**Fait (UI, cette session)** :
- `ClasseDto`/`ObtenirClassesHandler` (Application), `ServiceClasses`/`ServiceClassesLocal` (lecture) : `EstSupprime` désormais threadé jusqu'au DTO — la liste ne savait pas quelle classe est archivée avant ce correctif.
- `ClassesListeViewModel` : segmented control `FiltreStatutClasse` (Toutes/Actives/Archivées), `ArchiverClasseCommand`/`ReactiverClasseCommand` (même patron que `MatieresListeViewModel.ArchiverAsync` — `ServiceModal.Instance.ConfirmerAsync` puis rechargement complet).
- `ClassesFicheViewModel` : le bouton "Archiver la classe" du menu "…" était inerte depuis sa transcription d'origine (classes-fiche.html) — câblé sur `ArchiverCommand`/`ReactiverCommand`, `EstSupprime` basculé en place après confirmation (cette fiche ne se recharge jamais depuis l'Api).
- `ClassesListeView.axaml`/`ClassesFicheView.axaml` : badge de statut (Classes.success/danger), items de Flyout et boutons du volet/en-tête conditionnés sur `EstActive`/`EstArchivee`.
- 2 nouveaux fichiers de test (`ClassesListeViewModelArchivageTests.cs`, `ClassesFicheViewModelArchivageTests.cs`) : filtre, Archiver/Réactiver sur les deux écrans.

**Tests** : `GenieSoft.Client.Tests` 2095/2096 (1 ignoré, pré-existant) — aucune régression. `GenieSoft.Application.Tests` 43/43 (sous-ensemble Classe).

**Commits** (cette session) : `3417292` (plomberie `EstSupprime`), `80570ea` (ViewModels/XAML/tests).

**Écarts** : aucun.

## Mécanisme transverse Historique/traçabilité (Points 8.2, 12.4) — ✅ Terminé (2026-10-19)

`JournalAudit` existait et fonctionnait pour Finances/Utilisateurs/Dépenses, mais n'était branché ni sur l'emploi du temps ni sur les examens — deux modules explicitement demandés dans le cahier des charges comme devant conserver un historique.

**Point 8.2 (Emploi du temps)** : ni `CreerCreneauHandler`, ni `ModifierCreneauHandler`, ni `ServiceCreneauxEdtLocal` n'écrivaient dans le journal — `CreneauEdt.Modifier` réaffecte directement les champs, les anciennes valeurs étaient donc perdues sans trace. `ArchiverCreneauCommand` avait déjà `UtilisateurId` ; `CreerCreneauCommand`/`ModifierCreneauCommand` en gagnent un (optionnel, transmis par `CreneauxEdtController` depuis `ICurrentUserService`). Nouveau `ModulesAudit.EmploiDuTemps`. Client : `JournalAuditDecisions.Ajouter` sur les 3 méthodes mutantes (même patron que `ServiceNiveauxClassesLocal`).

**Point 12.4 (Examens)** : aucun des 4 handlers (`CreerSessionExamen`, `ExporterListeCandidats`, `MarquerCandidatsConvoques`, `EnregistrerResultatCandidat`) n'écrivait dans le journal — seuls les horodatages génériques existaient, écrasés à chaque transition. Les 4 commandes gagnent un `UtilisateurId` optionnel. Nouveaux `ModulesAudit.Examen`, `ActionsAudit.{Transmission,Convocation,EnregistrementResultat}`. Application uniquement (pas de service client local pour ce module, confirmé par l'audit).

**Tests** : 2 nouveaux tests par handler (persistance avec utilisateur / silence sans utilisateur) + 3 tests d'intégration SQLite réelle pour `ServiceCreneauxEdtLocal` (`ServiceCreneauxEdtLocalAuditTests.cs`). `GenieSoft.Application.Tests` 498/498, `GenieSoft.Api.Tests` 88/88 — aucune régression. Suite complète `GenieSoft.Client.Tests` : première exécution 1 échec inattendu (`PresentationSecuriteTests.Toutes_les_actions_du_catalogue_du_domaine_ont_un_libelle`, catalogue `LibellesAudit` incomplet pour les 3 nouveaux codes action) — corrigé (commit `2744fa3`, ajoute aussi les libellés des 2 nouveaux modules et des 3 nouvelles entités par balayage du même fichier), puis vert.

**Commits** : `3b53c5b` (Point 8.2), `cf59b82` (Point 12.4), `2744fa3` (correctif libellés).

**Écarts** : aucun.

## Point 1 — Paramètres : les deux types de période — ✅ Terminé (2026-10-19)

Collision de vocabulaire (pas un bug) : `PeriodeNotation` (Académique, intervalle daté, sert aux notes/bulletins) et `PeriodeFrais` (Frais, simple étiquette de catalogue sans date) sont deux concepts sans rapport qui ne partagent que le mot « période ». Verdict de l'audit : garder deux entités séparées (correct techniquement), lever l'ambiguïté par le vocabulaire affiché uniquement.

**Fait** : `AnneesScolairesViewModel.TitrePeriodes` : "Périodes de notation" → "Périodes pédagogiques". `ParametresFraisView`/`PeriodesFraisView` : onglet et titre de carte "Périodes" → "Rythmes de paiement", sous-titre reformulé (rappelle que la date limite se fixe à l'assignation, pas ici). Aucun changement de modèle de données, aucune migration — uniquement des libellés `Client`. `CommandParameter="periodes"` (clé technique) inchangé.

**Tests** : 3 tests existants mis à jour avec les nouveaux libellés (`AnneesScolairesViewModelTests`, `ParametresAcademiqueVuesTests`, `ParametresFraisVuesTests`). `GenieSoft.Client.Tests` 2098/2099 (1 ignoré, pré-existant) — aucune régression.

**Commit** : `9411c18`.

**Écarts** : aucun.

## Point 10.1 — Archiver/Réactiver une matière — ✅ Terminé (2026-10-19)

L'archivage de Matière fonctionnait déjà de bout en bout (Application/Api/Client), mais avait été conçu comme une **suppression logique définitive** — `EfMatiereRepository` filtrait unconditionnellement `!EstSupprime` sur `ObtenirParIdAsync` ET `ObtenirToutesAsync`, contrairement à la convention du reste du code (CategorieDepense/ModePaiement ne filtrent jamais au niveau repository ; chaque handler consommateur vérifie `EstSupprime` lui-même). Ce filtre rendait toute réactivation structurellement impossible : une matière archivée devenait introuvable, y compris par le handler censé la réactiver.

**Fait** :
- `EfMatiereRepository` : filtre `!EstSupprime` retiré des deux méthodes (commentaire explicite sur la raison). Corrige au passage un bug latent : `GenererBulletinsHandler` résolvait `nameMatiere` → "Matière inconnue" pour toute matière archivée après la génération d'un bulletin historique.
- Nouvelles `ReactiverMatiereCommand`/`Handler`/`Validator` (Application), endpoint `POST /api/matieres/{id}/reactiver` (Api, même permission `matiere.archiver`), `IMatiereRepository.ReactiverMatiereAsync` (Client), `ServiceMatieres`/`ServiceMatieresLocal` l'implémentent.
- **6 handlers Application qui référencent une Matière par Id pour une NOUVELLE écriture** (`CreerAffectationEnseignant`, `CreerCoefficientMatiere`, `CreerEvaluation`, `CreerPresence`, `CreerCreneau`, `ModifierCreneau`) gagnent un garde explicite `if (matiere.EstSupprime) throw ErreurValidationException(...)` — sans quoi le retrait du filtre aurait permis de référencer une matière archivée. `CreerEnseignantHandler`/`ModifierEnseignantHandler` filtrent désormais explicitement les matières archivées de `idsConnus` (même raison).
- `MatiereDto`/`MatiereApiDto` gagnent `EstSupprime` (même plomberie que `ClasseDto` au Point 7.5). 4 ViewModels client qui proposent une matière en sélection pour du NOUVEAU contenu (`EnseignantsNouveauViewModel`, `ModifierEnseignantViewModel`, `ClassesNouveauViewModel`, `CreneauEdtViewModel`, `ModifierClasseViewModel`) filtrent désormais `!EstSupprime` — les listes de RÉSOLUTION DE NOM pour l'affichage historique (Classes/EmploiDuTemps/Notes/Portails/Présences) restent volontairement non filtrées.
- `MatieresListeViewModel`/`MatieresFicheViewModel` : segmented control `FiltreStatutMatiere`, `ReactiverCommand`, badge de statut — même patron que Classe (Point 7.5).

**Tests** : 1 nouveau test par handler guard (6) + 2 (CreerEnseignant/ModifierEnseignant) + `ReactiverMatiereHandlerTests.cs` (2) + `MatieresListeViewModelArchivageTests.cs`/`MatieresFicheViewModelArchivageTests.cs` côté Client. `GenieSoft.Application.Tests` 508/508, `GenieSoft.Api.Tests` 88/88, `GenieSoft.Client.Tests` 2105/2106 (1 ignoré, pré-existant) — aucune régression.

**Écarts par rapport à l'audit** : le texte de l'audit comparait ce chantier à « NiveauClasse (Point 7.5) et Stages (9.1) » comme si ces entités avaient déjà une réactivation fonctionnelle — en réalité ni l'une ni l'autre n'a jamais eu de `Reactiver*` à aucun niveau (même filtre `!EstSupprime` bloquant sur `EfNiveauClasseRepository`/`EfStageRepository`, jamais résolu). Point 9.1 (Stages) devra donc répliquer le même correctif de filtre + audit des consommateurs, pas seulement ajouter une commande.

## Point 7.3 — Modifier une classe : bug « enseignant/matière non pris en compte » — ✅ Correctif minimal terminé (2026-10-19)

L'audit proposait deux correctifs, dans l'ordre : (1) un correctif minimal du bug (désactiver explicitement l'ancienne affectation), (2) un correctif de fond (multi-sélection « Matières enseignées », aligné sur le Point 7.2). **Seul (1) est traité ici** — (2) reste à faire, voir ci-dessous.

**Fait** : nouvelles `ArchiverAffectationEnseignantCommand`/`Handler`/`Validator` (Application), endpoint `DELETE /api/affectations-enseignants/{id}` (même permission que la création). `ObtenirAffectationsEnseignantsHandler`/`ServiceAffectationsEnseignantsLocal` filtrent désormais `!EstSupprime` (aucun consommateur n'a besoin de voir une affectation retirée, à la différence de Matière au Point 10.1). `ClasseCarte` gagne `TitulaireAffectationId` ; `ModifierClasseViewModel.EnregistrerAsync` archive l'ancienne affectation avant de créer la nouvelle quand la sélection change.

**Tests** : nouveau test de non-régression reproduisant exactement la cause racine documentée par l'audit. `GenieSoft.Application.Tests` 513/513, `GenieSoft.Api.Tests` 88/88, `GenieSoft.Client.Tests` 2106/2107 (1 ignoré, pré-existant) — aucune régression.

**Commits** : `953ebdc` (Application/Api), `5a1575a` (Client).

**Mise à jour 2026-10-22** : le correctif de fond du 7.3, le Point 7.2 et le Point 7.4 sont faits (section « Points 7.2, 7.3 (fond), 7.4 » plus bas, `RAPPORT.md` §118) ; les doublons de titulaire déjà en base sont désormais ramenés à un seul à l'enregistrement d'une classe. Le détail ci-dessous date du 2026-10-19.

**Reste à faire (hors périmètre de ce correctif)** :
- **Correctif de fond du Point 7.3** + **Point 7.2** (sélection multiple de matières à la création/modification d'une classe) : non traités, chantier UI plus large (nouvelles commandes Modifier/Retirer sur `AffectationEnseignant`, refonte du formulaire).
- **Données déjà en doublon** : si deux affectations `ProfesseurPrincipal=true` non archivées existaient déjà pour une même classe avant ce correctif, elles ne sont pas nettoyées automatiquement (l'audit ne demandait pas de migration de données pour cette revue).
- **Point 7.1** (reste : cartes Présence/Emploi du temps/Alertes de la fiche classe, dépendent des Points 11/8), **Point 7.4** (bouton "Dupliquer" inerte).

## Point 11 — Présences — ✅ Terminé (2026-10-19)

**11.1 (Faire l'appel)** : déjà opérationnel de bout en bout, confirmé par l'audit — rien à corriger.

**11.2 (Registre — bug « justification non enregistrée »)** : deux défauts distincts, pas un câblage manquant (le Handler serveur fonctionnait déjà). (a) Le menu "…" ne proposait "Marquer comme justifiée" que pour les lignes "En attente" (`IsVisible="{Binding EstEnAttente}"`) — une ligne "Non justifiée" n'avait aucun moyen d'être justifiée ; changé pour `!EstJustifiee`. (b) `MarquerJustifiee`/`MarquerSelectionJustifiees` ne mutaient que la propriété en mémoire sans jamais rappeler `AppliquerFiltreRegistre` (contrairement à `EnregistrerAppel`) — avec le chip "Justification : En attente" actif, une ligne juste justifiée restait affichée, donnant l'impression trompeuse que rien n'avait été enregistré. Les deux commandes rechargent désormais `_presences` puis `RafraichirLignesRegistre`, exactement comme `EnregistrerAppel`.

**Tests** : 2 nouveaux tests reproduisant exactement le bug signalé. `GenieSoft.Client.Tests` 2108/2109 (1 ignoré, pré-existant) — aucune régression. Aucune migration, aucun changement Application/Api (conforme à l'analyse de l'audit).

**Commit** : `dae8a57`.

**Écarts** : aucun.

## Point 5.3 — Retirer le bandeau « élèves archivés récemment » — ✅ Terminé (2026-10-19)

Retiré comme demandé explicitement par l'utilisateur (pas seulement une suggestion de l'audit). La réactivation reste accessible via le filtre *Inactifs*, déjà fonctionnel.

**Fait** : `ElevesArchivesRecemment`/`BlocAttentionDeplie`/`BasculerBlocAttention` (ViewModel) + le bloc XAML correspondant retirés. `EleveLigne.EstEnCoursDeReactivation` retirée avec : orpheline une fois ce bandeau disparu (sa seule raison d'être, documentée dans son propre commentaire cité par l'audit — `EleveLigne.cs:61` — était de piloter son spinner). 2 tests devenus sans objet supprimés, 2 assertions orphelines retirées des tests de réactivation existants.

**Tests** : `GenieSoft.Client.Tests` 2106/2107 (1 ignoré, pré-existant) — aucune régression.

**Commit** : `6dc7180`.

**Reste à faire (Point 5)** : 5.1 (archivage/réactivation d'un élève) bloqué sur Q5 — mais sa recommandation (a) (« semer un statut inactif par défaut à la création de l'établissement ») est indépendante de la réponse et pourrait être traitée séparément si besoin.

## Point 5.2 — Import CSV « énormément d'erreurs partout » — ✅ Terminé (2026-10-19)

L'import n'avait jamais été conçu pour un fichier produit par un logiciel autre que son propre bouton "Télécharger le modèle" : séparateur `;` codé en dur, date stricte `AAAA-MM-JJ` uniquement, encodage forcé en UTF-8 (BOM non retiré, "ANSI" non reconnu), en-tête toujours sautée par un `Skip(1)` systématique, sexe limité aux deux libellés exacts `Masculin`/`Féminin`.

**Fait** (`ImporterElevesViewModel.cs`, Client uniquement) :
- `DetecterSeparateur` : compte les occurrences de `;`/`,`/tabulation dans la 1re ligne, retient le plus fréquent (`;` gagne les égalités — comportement historique préservé).
- `PremiereLigneEstEnTete` : une "en-tête" n'est sautée que si sa colonne Date de naissance échoue au parsing (une vraie ligne de données a toujours une date valide à cette position) — corrige la perte silencieuse de la 1re élève d'un fichier sans en-tête.
- `EssayerAnalyserDate` : accepte `AAAA-MM-JJ`, `JJ/MM/AAAA`, `JJ-MM-AAAA`, et en dernier repli `MM/JJ/AAAA` (seulement quand aucun format jour-premier n'est valide, ex. "03/25/2012").
- `NormaliserSexe` : accepte M/F, H/F, Homme/Femme, Garçon/Fille en plus de Masculin/Féminin (insensible à la casse).
- `DecoderContenu`/`DecoderWindows1252` : détecte le BOM (UTF-8, UTF-16 LE/BE) ; sans BOM, tente l'UTF-8 strict puis se replie sur un décodeur Windows-1252 écrit à la main (évite une dépendance à `System.Text.Encoding.CodePages` pour ce seul repli) si des octets invalides sont rencontrés.

**Tests** : 9 nouveaux tests (séparateur virgule/tabulation, fichier sans en-tête, 3 formats de date jour-premier, repli mois-premier, 9 abréviations de sexe, décodage Windows-1252, BOM UTF-8). `GenieSoft.Client.Tests` 2124/2125 (1 ignoré, pré-existant) — aucune régression.

**Commit** : `3257f86`.

**Écarts** : aucun par rapport à l'audit.

## Point 9.1 — Stages : archiver/réactiver — ✅ Terminé (2026-10-19)

Même diagnostic structurel que Point 10.1 (Matière) : `EfStageRepository`/`LocalStageRepository` filtraient `!EstSupprime` sur `ObtenirParIdAsync` ET `ObtenirTousAsync`, rendant toute réactivation structurellement impossible (le socle `EntiteBase.Restaurer` existait déjà mais n'était câblé à aucun niveau au-dessus — confirmé par l'écart documenté au Point 10.1).

**Fait** :
- `EfStageRepository`/`LocalStageRepository` : filtre `!EstSupprime` retiré des deux méthodes. Stage étant une entité feuille (référencée par aucune autre table), aucun garde `EstSupprime` supplémentaire n'était nécessaire chez un consommateur, contrairement à Matière.
- Nouvelles `ReactiverStageCommand`/`Handler`/`Validator` (Application), endpoint `POST /api/stages/{id}/reactiver` (Api, même permission `stage.archiver`), `IStageRepository.ReactiverStageAsync` (Client), `ServiceStages`/`ServiceStagesLocal` l'implémentent.
- `StageDto`/`StageApiDto` gagnent `EstSupprime` (trailing, défaut `false`, pour ne casser aucun site d'appel positionnel existant).
- `StageLigne` gagne `EstSupprime`/`EstActive`/`EstArchive`. `StagesListeViewModel` : nouveau segment `FiltreStatutStage.Archives` (les segments temporels existants excluent désormais explicitement les stages archivés, qui étaient déjà exclus avant ce point — mais par le filtre du repository, retiré). Nouveau `ReactiverCommand`, même patron que `ArchiverCommand`/`ServiceModal.ConfirmerAsync`. `StagesListeView.axaml` : segment « Archivés », badge « Archivé », bouton « Réactiver » dans le volet de consultation (Stage n'a pas de fiche dédiée, contrairement à Matière/Classe).

**Régressions pré-existantes découvertes et corrigées en testant ce point (ni l'une ni l'autre causée par ce point)** :
- `GenieSoftLocalDbContextMigrationTests` : 4 assertions attendaient encore 17 migrations EF locales, alors que la migration `AjoutPermissionArchiverClasse` (Point 7.5, commit `581a20b`) avait fait passer le total réel à 18 sans que ce test soit mis à jour à l'époque — corrigé (17→18, commentaire mis à jour).
- `LocalStageRepositoryTests.Un_stage_archive_n_est_retourne_ni_par_...` verrouillait explicitement l'ancien comportement (stage archivé = introuvable) — réécrit pour verrouiller le nouveau comportement attendu par ce point (stage archivé reste trouvable).

**Tests** : 2 nouveaux tests (`ReactiverStageHandlerTests.cs`), 4 nouveaux tests client (filtre Tous/Archivés, Archiver, Réactiver dans `StagesListeViewModelTests.cs`), 1 nouveau test de permission (`ServiceStagesLocalDroitsTests`), 1 test réécrit (`LocalStageRepositoryTests`). `GenieSoft.Application.Tests` 515/515, `GenieSoft.Api.Tests` 88/88, `GenieSoft.Infrastructure.Tests` 55/55, `GenieSoft.Persistence.Commun.Tests` 6/6, `GenieSoft.Client.Tests` 2128/2129 (1 ignoré pré-existant, 1 échec isolé confirmé comme un flake de timing préexistant et sans rapport — `ConnexionViewModelTests`, repasse au vert seul), `GenieSoft.Client.Data.Tests` 209/209 — aucune régression imputable à ce point.

**Commit** : `3792843`.

**Écarts** : aucun par rapport à l'audit, au-delà des 2 corrections de régressions pré-existantes documentées ci-dessus.

## Point 6 — Modales trop grandes : hauteur maximale + défilement interne — ✅ Terminé (2026-10-19)

L'hôte de modale (`MainView.axaml`) n'imposait aucune contrainte de hauteur — chaque modale gérait (ou pas) sa propre taille. `ModifierEnseignantView`/`ModifierEleveView`/`ModifierClasseView`/`CreneauEdtView` n'avaient ni `MaxHeight` ni `ScrollViewer` interne et pouvaient déborder sur un écran peu haut (boutons hors écran) ; `StageView` était la seule exception, avec son propre `ScrollViewer`.

**Fait** : correctif posé à l'hôte uniquement (`MainView.axaml`), conformément à la recommandation du mécanisme transverse §4.6 — un `ScrollViewer` (Stretch sur les deux axes, défilement vertical automatique, horizontal désactivé) enveloppe désormais le `ContentControl` lié à `ModalActif`. Toutes les modales héritent du comportement sans aucune correction individuelle ; `StageView` et les petites modales de confirmation restent inchangées (le `ScrollViewer` de l'hôte n'intervient que si le contenu dépasse réellement la fenêtre).

**Écart par rapport à la recommandation** : la largeur fixe (`Width="ModalW"/"ModalWLg"`) posée par chaque modale n'a pas été retirée au profit d'un `MaxWidth` responsive — l'audit présentait ce remplacement comme une conséquence naturelle du correctif à l'hôte, mais le bug concret signalé (« boutons hors écran ») est un problème de hauteur, pas de largeur ; les largeurs fixes actuelles restent systématiquement inférieures à une fenêtre réelle, donc sans risque pratique. Retouché si un cas réel de débordement horizontal est signalé.

**Tests** : 1 nouveau test structurel (`MainViewModalHostTests.cs`) — vérifie que le `ScrollViewer` enveloppe le bon `ContentControl` (celui de `ModalActif`, pas celui d'`EcranActuel`) avec les bonnes propriétés de bornage. Pas de vérification visuelle pixel par pixel (1366×768/1024×600/téléphone, demandée par le plan de tests de l'audit) : aucun outil de rendu GUI disponible dans ce sandbox — le mécanisme de défilement lui-même est un comportement standard d'Avalonia, pas une logique propre à ce projet. `GenieSoft.Client.Tests` 2130/2131 (1 ignoré, pré-existant) — aucune régression.

**Commit** : `3069720`.

## Point 12.1/12.2/12.3 — Examens : retour en arrière, ajout de classe, détection des inscriptions — ✅ Terminé (2026-10-19)

12.4 (Historique) avait déjà été traité avec le mécanisme transverse (voir plus haut). Restaient 3 chantiers indépendants mais apparentés (tous trois ajoutent ou retirent des `CandidatExamen`/étapes de `SessionExamen`) :

**12.1 (retour en arrière)** : le cycle de vie de `SessionExamen` était strictement à sens unique (`Exporter`/`MarquerConvoques`/`MarquerResultatsRecus`, chacune refusant d'être appelée hors ordre), sans aucune méthode inverse. Ajout de `SessionExamen.AnnulerTransmission`/`AnnulerConvocation` (symétriques strictes, ne touchent jamais `CandidatExamen` — les résultats déjà saisis, s'il y en a, restent intacts) et des commandes Application correspondantes.

**12.2 (ajout de classe après création)** : `CreerSessionExamenCommand.ClasseIds` était l'unique point d'entrée pour fixer les classes concernées, figé à la création. Nouvelle commande `AjouterClasseSessionExamen`, utilisable seulement tant que la session est à l'étape `ListeConstituee`, qui réplique exactement le filtre « élève actif inscrit dans la classe » de `CreerSessionExamenHandler`.

**12.3 (détection automatique des inscriptions)** : `CandidatExamen` est un instantané figé, jamais recalculé. Nouvelle requête `DetecterNouveauxCandidats` (élèves inscrits après coup dans une classe déjà représentée dans la session, pas encore candidats — toujours vide une fois transmise, règle appliquée côté serveur) et commande `AjouterCandidatsDetectes`, qui re-détecte au moment de l'application plutôt que de faire confiance à un instantané potentiellement périmé transmis par le client.

**Décision transverse sur les permissions** : aucune nouvelle permission seedée. Chaque nouvelle commande réutilise la permission de l'action qu'elle prolonge ou annule (`AnnulerTransmission`→`session_examen.transmettre`, `AnnulerConvocation`→`session_examen.convoquer`, `AjouterClasse`/`AjouterCandidatsDetectes`→`session_examen.creer`) — évite entièrement la migration Infrastructure+Client.Data (seed+grant) et laisse `PousserChangementsHandler` déjà correct pour la revalidation serveur au push générique (ses commentaires ont été mis à jour pour rester exacts, les dictionnaires eux-mêmes n'ont pas changé).

**Fait (Client)** : `ISessionExamenRepository`/`ServiceSessionsExamen`/`ServiceSessionsExamenLocal` gagnent les 5 nouvelles opérations (la détection est en lecture seule, aucune permission). `SessionExamenPanneauViewModel` gagne `PeutAnnulerTransmission`/`PeutAnnulerConvocation`/`PeutAjouterClasse`/`ClassesDisponiblesPourAjout`/`NombreCandidatsDetectes`/`PeutAjouterCandidatsDetectes` et les 4 commandes correspondantes ; `ChargerAsync` sonde désormais la détection à chaque rechargement. `ExamensView.axaml` gagne les boutons « Annuler la transmission »/« Annuler la convocation » (visibles uniquement à l'étape que leur action directe vient de produire), un sélecteur « Ajouter une classe » et une bannière de détection.

**Tests** : Domaine (+6, dont les 2 refus hors-ordre), Application (+30 : 2 handlers de retour en arrière, le handler d'ajout de classe, la requête de détection, le handler d'application — chacun avec le test positif ET négatif de journal d'audit, convention établie au Point 12.4), Client (+6 comportementaux sur `ExamensViewModelTests`, +4 de permission sur `ServiceSessionsExamenLocalDroitsTests`). `GenieSoft.Domain.Tests` 925/925, `GenieSoft.Application.Tests` 545/545, `GenieSoft.Api.Tests` 88/88, `GenieSoft.Client.Tests` 2140/2141 (1 ignoré, pré-existant) — aucune régression.

**Écart découvert en testant, sans rapport avec ce point** : `GenieSoft.Client.Tests.Services.ServicesFraisTests` a échoué de façon flottante lors d'une exécution complète (2 tests), puis massivement en exécution isolée (20 tests) — cause identifiée : ces tests (comme beaucoup d'autres `*Local*Tests.cs`) appellent `GenieSoftLocalDbContext.OuvrirBaseParDefaut()`, qui ouvre un fichier SQLite réel et partagé (`bin/Debug/net10.0/geniesoft-local.db`, artefact de build, jamais suivi par git) plutôt qu'une base isolée par test — les exécutions répétées de `dotnet test` au cours de cette session avaient fini par accumuler 30 `TypeFrais` (le plafond métier). Résolu en supprimant ce fichier (régénéré automatiquement, vide, par la migration au prochain accès) ; aucun changement de code, rien à faire côté Points 12.1-12.3.

**Commit** : `d1a7c5f`.

**Écarts par rapport à l'audit** : aucun.

## Point 13.1 — Finance : assignation multi-périodes et paiement groupé — ✅ Correctif principal terminé (2026-10-19)

**Assignation multi-périodes** : entièrement livrée, bout en bout (Application/Api/Client/UI). `AssignerFraisViewModel`/`AssignerFraisView.axaml` remplacent le sélecteur de période unique par une liste à cocher (`PeriodesChoix`), chaque période gardant sa propre échéance éditable, un seul montant partagé pour toutes les périodes cochées (conforme à la maquette de l'audit). Nouvelle `CreerEcheanciersCommand` (Application, transactionnelle — tout ou rien) + `POST /api/echeanciers/lot` (Api) + `CreerEcheanciersAsync` (Client, HTTP et local).

**Paiement groupé** : capacité backend/service entièrement livrée et testée (`CreerPaiementsCommand`, `POST /api/paiements/lot`, `CreerPaiementsAsync` côté Client HTTP et local — recalcule la synthèse financière de l'élève une seule fois pour tout le lot, pas une fois par ligne). **La refonte de l'UI `EnregistrerPaiementViewModel`/View (sélection multiple d'échéanciers à cocher) n'a volontairement PAS été faite cette session** — cette modale porte déjà un sous-flux « Modifier l'échéancier » entièrement construit autour d'une sélection UNIQUE (`EcheancierSelectionne`), déjà testé ; le redessiner en liste à cocher sans pouvoir vérifier visuellement le résultat (aucun outil de rendu GUI dans ce sandbox) risquait de casser ce sous-flux sans moyen de le constater avant un retour utilisateur réel. La capacité reste exposée et prête pour cette refonte UI dans une session ultérieure.

**Permissions/migrations** : aucune nouvelle — les deux commandes groupées réutilisent la permission de la création simple correspondante (`echeancier.creer`/`paiement.creer`, même raisonnement que les Points 12.2/12.3 : même opération, juste groupée).

**Tests** : Application (+12 : `CreerEcheanciersHandlerTests`, `CreerPaiementsHandlerTests`, dont le refus "tout ou rien" sur une ligne invalide parmi plusieurs valides), Client (+3 comportementaux sur `AssignerFraisViewModelTests` pour le multi-sélection, +1 de permission sur `ServiceEcheanciersLocalDroitsTests`, 7 tests existants adaptés au nouvel appel groupé). `GenieSoft.Application.Tests` 557/557, `GenieSoft.Api.Tests` 88/88, `GenieSoft.Client.Tests` 2143/2144 (1 ignoré, pré-existant) — aucune régression.

**Commit** : `c2b2f3c`.

**Reste à faire (Point 13)** : refonte UI de "Enregistrer un paiement" — faite le 2026-10-23, voir la section « Point 13.1 — écran « Enregistrer un paiement » » plus bas et `RAPPORT.md` §123.

## Point 13.2 — Finance : traçabilité/historique des assignations — ✅ Terminé (2026-10-19)

**Rapport livré** : nouvelle `ObtenirAssignationsParEleveQuery`/`Handler` (Application) — une ligne par élève ACTIF de l'établissement avec son nombre d'échéanciers (toutes périodes/types confondus), 0 compris. Corrige une impasse réelle du tableau "Paiements" existant (`FinancesViewModel.RafraichirLignes`) qui ne groupe que sur les échéanciers déjà existants : un élève jamais assigné à aucun frais n'y apparaissait dans AUCUNE ligne, rendant impossible de repérer les oublis d'assignation en début d'année. `GET /api/echeanciers/assignations-par-eleve` (Api, permission réutilisée `echeancier.consulter`) + `ObtenirAssignationsParEleveAsync` (Client, HTTP et local — la version locale duplique le même calcul, pas d'accès à l'Application depuis le Client). Nouvel onglet "Assignations" dans `FinancesView`/`FinancesViewModel` : liste tous les élèves actifs avec leur nombre d'assignations, recherche (nom/matricule/classe), case "Jamais assigné uniquement" (isole le sous-rapport (a) de l'audit), pagination 20/page (même convention que les onglets Paiements/Dépenses), bouton "Assigner des frais" par ligne pour amorcer un élève à 0.

**Écart volontaire par rapport à l'audit (périmètre simplifié)** : l'audit demandait 3 sous-rapports — (a) élèves jamais assignés, (b) compteur d'assignations par élève, (c) "roster par assignation" (qui est assigné à telle période/tel type précis). (a) et (b) sont couverts par le même tableau (case à cocher). **(c) n'a pas été construit comme un 3ᵉ mode d'affichage dédié** (sélecteurs Type de frais + Période faisant basculer le tableau vers un roster détaillé) — cela aurait ajouté un second mode d'affichage, avec ses propres colonnes, dans un tableau déjà réutilisé par 2 rapports, sans pouvoir le vérifier visuellement dans ce sandbox (aucun outil de rendu GUI). Le même résultat reste atteignable manuellement dès aujourd'hui : l'onglet "Paiements" existant liste déjà tous les échéanciers réels, filtrables par recherche libre. Un 3ᵉ mode dédié reste une amélioration possible d'une session ultérieure, avec un retour utilisateur réel sur le tableau actuel en main.

**Hors périmètre, non traité (à documenter si demandé explicitement)** : l'indicateur "oublis probables" (incohérence inter-classes — ex. une classe où 90% des élèves sont assignés à une période mais 10% ne le sont pas, suggérant un oubli plutôt qu'une exception voulue) n'existe pas. Le filtre "Jamais assigné uniquement" couvre le cas simple (0 assignation, toutes classes) mais pas cette détection d'anomalie relative par classe — nécessiterait de définir un seuil arbitraire (quel écart signale un "oubli" ?), une question de produit plutôt qu'un bug à corriger silencieusement.

**Permissions/migrations** : aucune nouvelle — le rapport réutilise `echeancier.consulter` (même raisonnement que les Points 12.2/12.3/13.1 : lecture d'une donnée déjà accessible, juste reformée).

**Tests** : Application (+2 : `ObtenirAssignationsParEleveHandlerTests` — élève actif jamais assigné inclus à 0, élève inactif exclu), Client (+2 comportementaux sur `FinancesViewModelTests` — inclusion à 0 assignation, filtre "Jamais assigné uniquement"). `GenieSoft.Application.Tests` 559/559, `GenieSoft.Api.Tests` 88/88, `GenieSoft.Client.Tests` 2146/2147 (1 ignoré, pré-existant) — aucune régression.

**Commit** : `bd2d43d`.

## Point 2 — Notes & Bulletins : lot 1, rendu piloté par gabarit — ✅ Lot 1 terminé (2026-10-20)

**Contexte** : "le plus gros chantier" de l'audit (§9, complexité élevée), livré par lots selon la mitigation recommandée — (1) rendu piloté par gabarit + 2 gabarits système, (2) PDF+logo+signatures+impression lot, (3) sélection/annulation tracée, (4) DOCX. Ce point couvre le **lot 1 uniquement**.

**État constaté avant correctif (audit confirmé par relecture de code)** : `GabaritBulletin` existait déjà (entête HTML, pied de page, `ConfigurationMisePage` JSON, `ParDefaut`/`Systeme`) et `GenererBulletinsHandler` résolvait déjà le bon gabarit (établissement par défaut → système par défaut) — mais `ConfigurationMisePage` n'était JAMAIS interprété : aucun schéma C# ne le désérialisait, le rendu Client (`BulletinView.axaml`) était un tableau 5 colonnes figé qui ignorait totalement le gabarit. `LigneBulletin.MoyenneClasse`/`RangMatiere` étaient déjà calculées et stockées par matière mais jamais affichées. `SyntheseBulletin.Decision` était déjà tracée à la publication mais jamais affichée. La lettre d'en-tête affichait en dur "Complexe Scolaire Le Sahel" / "Niamey, Niger · Code établissement NE-NIA-00214" — un placeholder figé, sans rapport avec l'établissement réellement connecté, quel qu'il soit.

**Livré** :
- `SchemaMisePageBulletin` (Client) : schéma JSON minimal interprété — 3 indicateurs d'affichage (`AfficherMoyenneClasseParMatiere`, `AfficherRangParMatiere`, `AfficherRangGlobal`), tous `true` par défaut (comportement dégradé = tout afficher, jamais de perte silencieuse de donnée déjà calculée).
- 2 gabarits système seedés (`GabaritBulletinConfiguration.cs`, Infrastructure + Client.Data) calqués sur les 2 bulletins exemples de l'audit : "Général (avec rang)" (tout affiché) et "Professionnel (sans rang)" (aucune moyenne de classe/rang — l'établissement qui choisit ce gabarit juge sur les notes propres de l'élève, pas par comparaison).
- `Bulletin.GabaritBulletinId` (Domain, nullable) : trace désormais QUEL gabarit a réellement servi à générer chaque bulletin — `GenererBulletinsHandler` le renseigne systématiquement. Sans ce champ, le Client n'aurait aucun moyen de savoir quel schéma appliquer au rendu.
- `BulletinView`/`BulletinViewModel` : lettre d'en-tête réelle (`IEtablissementRepository`), 2 colonnes additionnelles (Moy. classe/Rang par matière) et le rang global, chacun masqué/affiché selon le gabarit résolu ; signataire de la direction (titre + nom) lu depuis `Etablissement.FonctionSignataire`/`NomSignataire` (Paramètres > Identité) plutôt qu'un libellé générique "Direction" — propriété de l'établissement, pas du gabarit, puisque c'est la même personne qui signe quel que soit le rendu choisi ; bloc "Décision" affiché si renseigné.
- Chaîne Client complète pour lire les gabarits hors-ligne : `IGabaritBulletinRepository`/`ServiceGabaritsBulletin` (HTTP)/`ServiceGabaritsBulletinLocal` (SQLite) + `LocalGabaritBulletinRepository` (Client.Data) — n'existait pas du tout avant ce lot (le Client ne pouvait lire aucun gabarit).

**Écart volontaire par rapport à l'audit (périmètre simplifié)** : le schéma ne couvre QUE l'affichage des colonnes déjà calculées — pas le "mode de moyenne finale" (`/20` simple | `(MS1+MS2)/2` | semestrielle pondérée) listé dans le schéma cible de l'audit §6.A. Les 2 bulletins exemples ne différaient, à données égales, que par la présence ou non du rang — `(MS1+MS2)/2` combine en réalité 2 bulletins de périodes différentes en un bulletin annuel, un type de document que `GenererBulletinsHandler` (un seul appel = une seule période) ne produit pas aujourd'hui : changer le calculateur est un chantier Application distinct (risque sur `BulletinCalculateur`, déjà couvert par 8 tests existants), hors périmètre d'un lot "rendu". Le split devoir/composition (§6.B) et la sélection/annulation de notes tracée (§6.C) restent les lots 3 et suivants.

**Bug latent découvert et corrigé en préalable (sweep après bug)** : `MigrationsLocales` (pont de rattrapage pour les bases SQLite locales très anciennes, jamais rejouées par de vraies migrations EF) n'avait AUCUNE étape créant "gabarit_bulletin"/"bulletin"/"ligne_bulletin"/"synthese_bulletin" — comme "appareil"/"enseignant_matiere" avant elles (Etape14/15), ces 4 tables n'étaient créées QUE par le `Up()` d'InitialCreate, jamais par ce pont, sans consequence tant qu'aucune migration postérieure n'y touchait. `AjoutGabaritBulletinIdFk` (ajout de la colonne `GabaritBulletinId`) est la première à le faire, ce qui aurait fait échouer `Migrate()` avec "no such table: bulletin" sur une base vraiment ancienne, jamais rattrapée. Corrigé par une nouvelle **Etape16** (même patron CreerTableSiAbsente qu'Etape9/10/14/15). Un second niveau du même bug a été débusqué EN TESTANT ce correctif : le rebuild SQLite nécessaire pour ajouter une FOREIGN KEY à une table existante (`AddForeignKey` → `CREATE TABLE ef_temp_bulletin` avec TOUTES les FK de "bulletin") échoue avec "no such table: main.utilisateur" dès que PRAGMA foreign_keys est actif (constaté empiriquement : Database.Migrate() l'active malgré la configuration `ForeignKeys=false` du projet) ET qu'une des 4 tables référencées par "bulletin" (`classe`/`utilisateur`/`inscription`/`periode_notation`) n'existe pas — ces 4 tables avaient le MÊME trou latent qu'"appareil" avant elles, jamais exercé jusqu'ici. Etape16 les crée donc elles aussi. Scindé la migration colonne+seed (`AjoutGabaritBulletinIdEtGabaritsSystemeBulletin`) de la migration FK+index (`AjoutGabaritBulletinIdFk`) — un `InsertData` suivi d'un `AddForeignKey` dans UNE même migration déclenche un avertissement EF Core ("NonTransactionalMigrationOperationWarning", PRAGMA foreign_keys ne peut pas être (dés)activé au milieu d'une transaction) ; les séparer est la correction qu'EF Core recommande lui-même dans ce message.

**Permissions** : aucune nouvelle — lecture d'un gabarit déjà protégé par `gabarit_bulletin.consulter` (endpoint `GET /api/gabarits-bulletin` déjà existant).

**Tests** : Domain (+1 : `Bulletin.GabaritBulletinId` par défaut null/explicite), Application (assertions enrichies sur 2 tests existants : `GenererBulletinsHandlerTests`/`ObtenirBulletinsHandlerTests`), Client.Data (+1 nouveau fichier `LocalGabaritBulletinRepositoryTests`, assertions enrichies sur `GenieSoftLocalDbContextMigrationTests` couvrant Etape16), Client (+3 comportementaux sur `BulletinViewModelTests` : colonnes masquées par gabarit, signataire réel, décision affichée ; 1 assertion de registre `EnregistrementServicesTests` remontée). `GenieSoft.Domain.Tests` 926/926, `GenieSoft.Application.Tests` 559/559, `GenieSoft.Infrastructure.Tests` 55/55, `GenieSoft.Api.Tests` 88/88, `GenieSoft.Client.Data.Tests` 211/211, `GenieSoft.Client.Tests` 2149/2150 (1 ignoré, pré-existant) — aucune régression.

**Reste à faire (Point 2)** : lot 2 (PDF/DOCX, logo rendu, signatures/cachet, impression en lot — Point 14), lot 3 (sélection/annulation de notes tracée), mode de moyenne finale (différé, voir écart ci-dessus), écran de gestion des gabarits personnalisés par établissement (Création existe déjà côté Api, aucun écran Client ne l'exploite).

**Commit** : `8aad66a`.

## Point 7.1 — Fiche classe : cartes "Présence aujourd'hui" et "Faire l'appel" — ✅ Partiellement terminé (2026-10-20)

**Livré** : la carte "Présence aujourd'hui" (`ClassesFicheView`) affichait en dur "8/10 présents", "96,4 % établissement" et "5 septembre 2026" quelle que soit la classe ou la date réelles. `ClassesFicheViewModel.RafraichirPresenceAujourdhui` calcule désormais le vrai décompte du jour pour cette classe via `IPresenceRepository` (déjà utilisé par le Point 11, aucune nouvelle dépendance serveur) : nombre de présents réels, effectif réel de la classe, taux de présence réel, détail "X absent(s), Y retard(s)" et date du jour. Distingue explicitement "aucun appel fait aujourd'hui" (`AAppelAujourdhui=false`, badge "Appel non fait") de "0 % de présence" (appel fait, personne présent) — les deux auraient sinon affiché le même "0" trompeur. La barre de progression réutilise le convertisseur `PourcentageEnColonneProgression` déjà utilisé par `ClassesListeView`/`StatistiquesView`, au lieu d'un `80*,20*` figé.

« Faire l'appel » était inerte depuis l'origine ("cible un écran qui n'existe pas encore") — devenu faux depuis le Point 11 (Présences, terminé). Nouveau `ContextePresencesClasse` (même patron que `ContexteEmploiDuTempsClasse`) : le bouton navigue désormais vers l'écran Présences réel avec cette classe présélectionnée (`PresencesViewModel` préfère la classe du contexte à son défaut `FirstOrDefault()`).

« Imprimer la liste » (menu "…") retiré — aucune capacité d'impression réelle n'existe dans ce projet, même raisonnement que partout ailleurs (Bulletins, Emploi du temps, Enseignants…). `Spacing` explicite ajouté au `StackPanel` du Flyout "…" (manquait, contrairement au reste du fichier).

**Hors périmètre de ce correctif (reste du Point 7.1)** : le résumé de la carte "Emploi du temps" ("20 h de cours par semaine…") reste démonstratif — nécessite d'agréger les vrais `CreneauEdt` (Point 8, pas encore traité). La carte "Alertes" reste un `EmptyState` sans source réelle — mais ce n'est pas une impasse spécifique à Classes : aucune entité de ce projet n'a de système d'alertes réel, Élèves/Enseignants ont exactement le même `EmptyState` figé ; inventer un système d'alertes transverse serait hors périmètre d'un correctif Classes. Le bouton retour (flèche) reste inerte, même statut que sur les fiches Élèves/Enseignants (navigation réelle différée, non spécifique à ce point).

**Permissions/migrations** : aucune — lecture d'une donnée déjà accessible (`IPresenceRepository`, déjà protégé par ses propres permissions Présences).

**Tests** : Client (+3 comportementaux sur `ClassesFicheViewModelTests` : calcul du taux réel, distinction "pas d'appel"/"0 %", navigation `FaireAppel`), 3 fichiers mécaniquement étendus pour la nouvelle dépendance `IPresenceRepository` (`ClassesListeViewModelVoletTests`, `ClassesFicheViewModelModifierTests`, `ClassesFicheViewModelArchivageTests`). `GenieSoft.Client.Tests` 2152/2153 (1 ignoré, pré-existant) — aucune régression.

**Commit** : `f3080e4`.

## Points 7.2, 7.3 (fond), 7.4 — Classes : plusieurs matières, « Dupliquer l'année » — ✅ Terminé (2026-10-22, commit `4d1b54a`)

- **7.2 / 7.3 (fond)** : « Matières enseignées » partagé par « Nouvelle classe » et « Modifier la classe » (`SelectionMatieresEnseignees`, `SelectionMatieresEnseignantsView`) ; le titulaire est un drapeau sur une affectation, jamais deux par classe ; enregistrement rejouable sans doublon. Corrige aussi la **salle perdue** à la création d'une classe (`ServiceClassesLocal`).
- **7.4** : bouton « Dupliquer {année source} » (source = année en cours, cible = la suivante), classes actives + matières + enseignants + titulaire, jamais les élèves, jamais de doublon en relançant (`DuplicationStructureAnnee`).
- Détail, décisions, bugs et tests : `RAPPORT.md` §118.1, §118.2, §118.5, §118.8.

## Point 8 — Emploi du temps : export, disponibilités, duplication de jour, conflits visibles — ✅ Terminé (2026-10-22, commit `4d1b54a`)

- **8.6** export CSV : tous les cours d'une cellule, triés, plancher 8 h comme l'écran.
- **8.1** classe + enseignant + salle bloquants avec message précis : modale (bouton grisé), `ServiceCreneauxEdtLocal` (garde-fou réel), `CreneauEdtValidateur` côté Application (salle ajoutée). Règle Client : `DisponibiliteCreneaux`.
- **8.4** « Dupliquer ce jour vers… » (menu par colonne), même contrôle de disponibilité, rejouable sans doublon.
- **8.3 / 8.5** cours en conflit : bordure rouge, icône, info-bulle, bannière de synthèse.
- **Corrigés en route** : cours tronqués à 36 px dans la grille (thème de `Button`), sélection perdue après chaque action.
- **Limites** : contrôle par poste hors ligne (conflit possible entre postes, visible en rouge après synchronisation) ; en-tête de la page débordant à 700 px (antérieur). Voir `RAPPORT.md` §118.3, §118.5, §118.6.

## Point 7.1 (reste) — carte « Emploi du temps » de la fiche classe — ✅ Terminé (2026-10-22, commit `4d1b54a`)

Le résumé est calculé depuis les créneaux réels (`ResumeEmploiDuTempsClasse`) : volume horaire de la semaine et jours occupés. Restent du Point 7.1 : carte « Alertes » (aucune source d'alertes dans le projet) et flèche de retour inerte. Voir `RAPPORT.md` §118.4.

## Point 2, lot 2 — Modèles de bulletin gérables, « Formation professionnelle », modèle par niveau — ✅ Terminé (2026-10-22, commit `4d1b54a`)

- Un modèle = un gabarit avec une **définition typée** (versionnée, archivable). Choix : modèle du niveau → défaut de l'établissement → défaut GénieSchool → modèle intégré (`ChoixModeleBulletin`, le même pour l'aperçu du poste et le serveur).
- Écran **Paramètres académiques → Bulletins** : dupliquer, modifier (nouvelle version si un bulletin validé l'utilise), utiliser par défaut, retirer, choisir le modèle de chaque niveau. Réservé au droit `gabarit_bulletin.creer`.
- Page A4 et Word du modèle « Formation professionnelle » d'après la maquette validée.
- Migration `AjoutModelesBulletinEtCategories` (serveur + poste) : catégories des types d'évaluation, nature/ordre/groupe des matières, définition des modèles, modèle par niveau.
- Changement : plus de refus « aucun gabarit par défaut » — sans modèle, le modèle intégré s'applique.
- Détail et tests : `RAPPORT.md` §119.

## Point 2, lot 5 (2.5) — Neutraliser une note, annuler une évaluation — ✅ Terminé (2026-10-22, commit `4d1b54a`)

- Neutraliser une note (motif obligatoire, réversible, barrée, ne compte plus) et annuler une évaluation (motif obligatoire, à tout statut, réversible) : **jamais de suppression**, tracé au journal des notes / d'audit dans la même sauvegarde.
- Droits : l'enseignant avant le verrouillage, la direction ensuite. Plus aucune saisie sur une évaluation annulée ni sur une note neutralisée.
- Exclus des calculs : synthèses du serveur, aperçu du bulletin du poste, résumé de l'écran de saisie.
- Migration `AjoutNeutralisationEtAnnulation` (serveur + poste).
- **Limites** : pas d'endpoint HTTP ; portails et fiche élève ne tiennent pas encore compte de l'état ; rattrapage, N meilleures notes, sélection figée, validation avec code de vérification et blocage impayé non faits. Détail : `RAPPORT.md` §120.
- Tests Application remis d'aplomb (ils ne compilaient plus depuis le lot 2).

## Point 2, lot 4 — Conseil de classe — ✅ Terminé (2026-10-23, commit `4d1b54a`)

- Par classe et période : conduite, travail, distinction, décision et appréciation générale de chaque élève, plus une appréciation par matière. Motif obligatoire (10 à 300 caractères) quand distinction ou décision s'écartent de la proposition du moteur.
- Écran : bouton « Conseil de classe » de l'onglet Bulletins de « Notes & bulletins » ; modale à deux onglets (Décisions, Appréciations).
- Le bulletin (aperçu, PDF, Word) montre le choix du conseil à la place des propositions et l'appréciation de l'enseignant à la place de la suggestion du modèle.
- Droits existants réutilisés (`bulletin.generer`, `note.creer`) ; une entrée d'audit par ligne créée ou modifiée ; tables synchronisées, pas d'endpoint HTTP.
- Migration `AjoutConseilDeClasse` (serveur + poste).
- **Limites** : pas de droits fins ni de restriction par matière d'enseignant, pas de validation figée / code de vérification / blocage impayé, portails et fiche élève non adaptés, écran non lancé réellement. Détail et résultats : `RAPPORT.md` §121.

## Point 2, impression des bulletins — ✅ Terminé (2026-10-23, commit `4d1b54a`)

- Bouton « Imprimer » (écran Bulletin) et « Imprimer tous les bulletins » (Notes & bulletins › Bulletins) : le PDF de l'export est déposé dans un dossier temporaire (nettoyé après un jour) et ouvert dans le lecteur PDF du système, qui imprime.
- **Limites** : dépend d'un lecteur PDF installé ; PDF seulement ; pas de validation/figement ni de blocage impayé ; ouverture réelle non testée. Détail : `RAPPORT.md` §122.

## Point 13.1 — écran « Enregistrer un paiement » (paiement groupé) — ✅ Terminé (2026-10-23, commit `4d1b54a`)

- La modale devient une **liste à cocher** des échéances au solde non nul (la plus ancienne d'abord, la première cochée), avec le **montant de chaque ligne** (solde ou paiement partiel), « Tout cocher », le **total à encaisser** et une pastille « En retard ». « Modifier » est sur chaque ligne.
- Un paiement et un **reçu par échéance** (numéro de base + « -1 », « -2 »…) ; une échéance = l'appel d'avant, plusieurs = `POST /api/paiements/lot` (tout ou rien).
- **Limites** : pas de répartition automatique d'un montant reçu ; pas de reçu unique pour le lot (à voir au Point 14.5) ; le service local ne contrôle pas `paiement.creer`. Capture : `PLAN/Finance/rendu-enregistrer-paiement.png`. Détail et tests : `RAPPORT.md` §123.

## Point 14 — Documents : Attestation supprimée, reçu et certificat de scolarité en PDF et Word — ✅ Terminé (2026-10-23, commit `4d1b54a`)

- **14.3** : « Attestation » retirée (enum, filtre, modale de génération) ; les anciens documents `attestation_scolarite` restent visibles, comme certificats.
- **14.5 — Reçu** : page A4 dynamique (logo, nom, coordonnées et signataire de Paramètres › Identité ; plus aucun littéral en dur), bandeau « annulé », « Exporter » PDF/Word et « Imprimer ».
- **14.4 — Certificat de scolarité** : texte écrit d'après l'élève, sa classe, l'année et l'établissement (accords né/née…), refusé pour un élève sans inscription ; PDF, Word et impression depuis l'écran Certificat et depuis la ligne « Certificat » de l'écran Documents.
- Un seul moteur d'export (celui du bulletin) pour les trois documents. Captures : `PLAN/Documents/`.
- **Limites** : un reçu par échéance pour un paiement groupé ; cachet = emplacement à tamponner ; carte scolaire toujours en texte. Détail et tests : `RAPPORT.md` §124.

## Logo GénieSchool — ✅ Terminé (2026-10-23, non commité)

**Fait** : le logo fourni (`PLAN/Logo/genieschool.png`) remplace les 7 pastilles « G » en texte (barre latérale dépliée et repliée, 4 écrans d'accès, portail, tableau de bord web) et l'icône Avalonia (fenêtre, exécutable Windows, favicon, écran de démarrage du navigateur, icône Android). Un seul contrôle, `MarqueGenieSchool`, avec une variante inversée pour les fonds verts (le logo d'origine, vert foncé, y disparaît), un filigrane sur le panneau de connexion, et un script `scripts/generer-marque.py` qui régénère tous les fichiers. Le logo de l'école sur les documents n'est pas touché.

**Tests** : `MarqueGenieSchoolTests` (24), `AppShellContrasteTests` adaptés. Détail et captures : RAPPORT.md §126.

## Autres points de l'audit (Points 4, 5.1, 9.2, 14)

⏳ **Reste** : Point 4 (bloqué sur Q4), Point 3.1 B (bloqué sur Q3), Point 5.1 (bloqué sur Q5), Q6, Point 2 : mode de moyenne finale (le conseil de classe §121 et l'impression §122 sont faits), Point 9.2 (aucun correctif requis). Les Points 7.1 (EDT), 7.2, 7.4, 8.1 et 8.3 à 8.6 sont traités ci-dessus.

*(Texte d'origine de ce paragraphe, daté du 2026-10-20, conservé pour l'historique :)* ⏳ Pas encore commencés — l'ordre d'implémentation validé est celui de `PLAN/RECOMMANDATIONS.md` (section « Ordre d'implémentation justifié ») : Point 3.2 (traité, lots 1-6) → Point 7.5 (traité) → Point 4 (bloqué sur la question factuelle Q4 : motifs de quarantaine) → Point 3.1 (A traité, B bloqué sur Q3) → mécanisme transverse Historique (traité) → Point 1 (traité) → Points 10/7 (10.1 traité, 10.2 déjà conforme selon l'audit, 7.3 correctif minimal traité, 7.1 présence/appel traités ; reste 7.1 Emploi du temps (bloqué sur Point 8), 7.2, 7.4) → Point 8 (reste 8.1/8.3-8.5, hors l'historique déjà traité) → Point 11 (traité) → Point 5 (5.3 et 5.2 traités ; reste 5.1 bloqué sur Q5) → Point 9 (9.1 traité ; 9.2 confirmation d'un choix de conception déjà correct, aucun correctif requis) → Point 6 (traité) → Point 12 (traité intégralement, 12.1-12.4) → Point 13 (traité intégralement — 13.1 assignation multi-périodes/paiement groupé backend, UI de "Enregistrer un paiement" différée ; 13.2 traçabilité, périmètre simplifié) → Point 2 (lot 1 traité — rendu piloté par gabarit ; reste lots 2-3 et le mode de moyenne finale) → Point 14.

## Réponses aux questions factuelles Q3-Q6 et correctifs (2026-10-24)

**Q4 (Point 4, quarantaine)** — motif donné par l'utilisateur : table `utilisateur`, opération `Modification`, « la gestion des utilisateurs et des rôles est gérée exclusivement par le serveur via des endpoints dédiés — aucune modification n'est acceptée depuis le client via la synchronisation générique. » Cause racine confirmée (hypothèse H2 de l'audit) : `ServiceAuthLocale.SeConnecterAsync`/`RestaurerAsync` met à jour `Utilisateur.DerniereConnexion`/`TentativesEchec` à **chaque connexion hors-ligne** par un `SaveChanges` normal — cette écriture finissait dans l'Outbox, était rejetée à chaque synchro, puis mise en quarantaine après 3 tentatives, à chaque connexion hors-ligne de n'importe quel compte.

**Correctif** : `OutboxSaveChangesInterceptor` n'enfile plus jamais les tables `utilisateur`/`utilisateurrole`/`appareil` — le serveur les refuse par conception, aucune écriture locale sur ces 3 tables ne doit atteindre l'Outbox. N'affecte pas la réception de ces mêmes tables au PULL (toujours nécessaire pour l'authentification hors-ligne). 2 tests de `MoteurSynchronisationQuarantaineTests.cs` qui construisaient leur DTO entrant via l'Outbox pour la table "utilisateur" ont dû être adaptés (construction directe depuis l'entité, nouvelle méthode `DtoDepuisSansOutbox`) — comportement testé inchangé, seule la méthode de construction du test change.

**Bug supplémentaire trouvé en testant Q4** : l'utilisateur a aussi signalé un plantage complet de l'application en modifiant un élève sans le droit `eleve.modifier` — `ModifierEleveViewModel.EnregistrerAsync` n'attrapait pas le `DomainException` de `GardeDroits.Exiger`, qui remontait non géré à travers `AsyncRelayCommand` et fermait tout le programme. Corrigé, puis balayage de tout `ViewModels/` (règle du projet : sweep après bug) qui a trouvé 3 autres écrans avec exactement le même défaut, tous corrigés : `StageViewModel.EnregistrerAsync` (`stage.creer`/`stage.modifier`), `AjouterTuteurViewModel.EnregistrerAsync` (`tuteur.creer`/`eleve_tuteur.creer`), `GenererDocumentViewModel.GenererAsync` (`document_genere.creer`). ~90 autres appels mutants de `ViewModels/` vérifiés sains (catch déjà complet ou filet générique).

**Q5 (Point 5.1, réactivation élève)** — bug confirmé : `ChangementStatutEleve.ReactiverAsync` choisissait le statut **par son CODE "ACTIF"** sans jamais vérifier `CompteCommeActif` sur cette branche précise — si l'établissement a un statut nommé "ACTIF" mais mal configuré (case décochée), la réactivation affiche un message de succès tout en laissant `Eleve.Actif = false` en base. Corrigé : le code "ACTIF" ne compte plus que si `CompteCommeActif` est vrai, sinon repli sur un statut réellement actif (comportement déjà prévu pour l'autre branche du `??`, juste absent de la première).

**Q6 (synchronisation refusée, compte « surveillant »)** — rôle confirmé = Vie scolaire, en ligne. Le correctif « socle » du 2026-10-17 (voir commentaire de `RolePermissionConfiguration.cs`) accorde déjà à Vie scolaire les permissions nécessaires à la synchro elle-même et à son propre domaine (Présences/Discipline) — aucune lacune de permission trouvée par relecture de code. **Reste à faire** : retest réel par l'utilisateur ; si le problème persiste, il faudra le message d'erreur exact pour aller plus loin (pas de code à corriger sans ça).

**Q3 (Point 3.1.B, bug de connexion)** : pas de nouvelle information (utilisateur non certain de l'état réseau ni de l'identifiant exact saisi) — reste ouvert, non bloquant.

**Tests** : `GenieSoft.Client.Tests` 2569/2570 (1 ignoré, pré-existant), `GenieSoft.Client.Data.Tests` 212/212 — aucune régression.

**Commit** : `49bf847`.

## Mot de passe oublié — lot 1 (durcissement) — ✅ Terminé (2026-10-24)

**Décisions de l'utilisateur** : pas de 2FA pour les administrateurs d'établissement (la 2FA ira sur le tableau de bord GénieSoft, lot 3) ; pas de règle « deux administrateurs obligatoires » ; pas de limite de validité des identifiants hors-ligne (une école sans Internet pendant des semaines serait bloquée).

**Fait** :
- **Mots de passe affichés en clair partout** (constaté en auditant l'œil) : le gabarit TextBox du projet (`Champs.axaml`) ne transmettait pas `PasswordChar` au présentateur. Corrigé à la source pour tous les écrans ; test qui lit le texte réellement affiché, avec de vrais clics souris (`MasquageMotDePasseTests`). Commit `1f8a933`.
- **Connexion** : même réponse pour identifiant inconnu, mauvais mot de passe et compte verrouillé (message qui mentionne le blocage) ; désactivé et suspendu ne sont révélés qu'avec le bon mot de passe ; hachage calculé même pour un identifiant inconnu ; limite par IP sur `/api/auth/login` (30 / 5 min). Seuils et message dans une règle unique du Domaine (`PolitiqueConnexion`). Connexion hors-ligne alignée. Commit `a5d2ed2`.
- **Sessions coupées** : `Utilisateur.TamponSecurite` dans chaque jeton, vérifié à chaque requête ; renouvelé au changement ou à la réinitialisation du mot de passe, à la désactivation et au changement de rôle. Changer son propre mot de passe renvoie un nouveau jeton (la session en cours continue, les autres sont coupées) ; le poste le reprend seul.
- **Mot de passe temporaire valable 72 h** (création de compte et réinitialisation), refusé ensuite en ligne comme hors-ligne avec un message clair. Comptes existants repris par la migration.
- **Réinitialisation par un administrateur** : il confirme avec son propre mot de passe, revérifié par le serveur (échec compté pour le verrouillage) ; nouvelle modale `ReinitialiserMotDePasseViewModel` (erreur sous le champ, œil, adaptée aux écrans étroits) dans la liste et la fiche Utilisateurs.
- **Bug existant corrigé au passage** : un mauvais « mot de passe actuel » dans Paramètres › Sécurité renvoyait 401, que le poste affichait comme « Votre session a expiré » ; c'est désormais 400 avec le bon message.

**Migration** : `AjoutTamponSecuriteEtExpirationMotDePasseTemporaire` (serveur + poste) ; Étape 16 de `MigrationsLocales` adaptée (retire les deux colonnes à la création d'une très vieille table `utilisateur`).

**Reste** : lot 2 (codes de secours + écran « Mot de passe oublié » réel), lot 3 (2FA du tableau de bord GénieSoft), lot 4 (récupération assistée par GénieSoft).

## Mot de passe oublié — lot 2 (codes de secours) — ✅ Terminé (2026-10-24)

**Principe** (validé par l'utilisateur) : chaque administrateur dispose de 10 codes à usage unique, affichés une seule fois, à imprimer ou recopier et à ranger en lieu sûr. En cas d'oubli, il choisit lui-même un nouveau mot de passe depuis l'écran de connexion. Les autres comptes restent réinitialisés par leur administrateur. Pas d'e-mail, de SMS ni de WhatsApp (vol de carte SIM, adresses peu tenues, coût).

**2a — serveur** (commit `3b86aba`) : table `code_secours` propre au serveur (jamais synchronisée), seule une empreinte SHA-256 liée au compte est stockée ; `GET/POST /api/utilisateurs/moi/codes-secours` (administrateurs, mot de passe exigé, réponse non mise en cache) ; `POST /api/auth/recuperation` (anonyme, limite par IP, réponse unique pour identifiant inconnu / code faux / compte bloqué, échec compté, nouveau mot de passe contrôlé avant de consommer le code, sessions coupées, audit). Migration `AjoutCodesSecours` (serveur uniquement).

**2b — écran « Mot de passe oublié »** (commit `feeeafc`) : vrai formulaire (identifiant, code, nouveau mot de passe avec critères, confirmation), messages propres à chaque cas, écran de réussite avec les codes restants ; lien depuis la connexion et retour ; panneau de gauche réel (et corrigé aussi sur « Première connexion ») ; adapté aux écrans étroits.

**2c — Paramètres › Sécurité** (commit `43945a0`) : carte « Codes de secours » (état, alerte s'il en reste 3 ou moins, ou aucun) ; modale en deux temps (mot de passe, puis les 10 codes une seule fois avec Imprimer / Enregistrer en PDF / Copier, fermeture possible seulement après avoir coché « je les ai rangés ») ; feuille A4 imprimable (compte, établissement, date, cases à cocher, mode d'emploi). Le PDF d'impression va dans un dossier temporaire à part, effacé au bout de 10 minutes. Captures : `PLAN/MotDePasse/`.

**Reste** : lot 3 (2FA du tableau de bord GénieSoft), lot 4 (récupération assistée par GénieSoft). Proposer la génération des codes juste après l'amorçage d'un établissement (aujourd'hui : bandeau d'alerte « aucun code » dans Paramètres › Sécurité).

## Mot de passe oublié — lot 3 (2FA du tableau de bord GénieSoft) — ✅ Terminé (2026-10-24, commit `cfbde23`)

**Décision de l'utilisateur** : la double authentification va sur le tableau de bord GénieSoft (`dashboard-controle/`), pas sur les comptes des établissements.

**Fait** : connexion en deux étapes (mot de passe → étape intermédiaire de 5 min → code TOTP à 6 chiffres de l'application d'authentification ; code à usage unique, 5 échecs renvoient au mot de passe, limite par IP). Activation une seule fois : tant que `CompteAdmin__SecretDoubleAuthentification` n'est pas configuré, le dashboard reste fermé ; après le mot de passe, une page affiche un code QR + la clé, exige un premier code, puis donne la valeur à poser dans la configuration du service (Render › Environment). Une fois configurée, l'activation est impossible. Session ramenée à 30 min d'inactivité (14 jours auparavant), cookies HttpOnly/Secure/SameSite=Strict, sessions sans 2FA refusées. Captures : `PLAN/DoubleAuthentification/`.

**Mise en service (à faire une fois, après déploiement du dashboard)** : se connecter (mot de passe) → scanner le QR → saisir le code → copier la valeur affichée dans la variable `CompteAdmin__SecretDoubleAuthentification` du service dashboard sur Render → le service redémarre → se reconnecter (mot de passe + code). Téléphone perdu : poser une nouvelle valeur (vider la variable relance l'activation).

**Reste** : lot 4 (récupération assistée d'un administrateur d'établissement depuis le dashboard).

## Mot de passe oublié — lot 4 (récupération assistée par GénieSoft) — ✅ Terminé (2026-10-25, commit `e33302c`)

**Principe** (validé par l'utilisateur) : dernier recours, quand un administrateur a perdu son mot de passe **et** ses codes de secours, et qu'aucun autre administrateur de l'école ne peut le réinitialiser. GénieSoft ne voit jamais l'ancien mot de passe. Il crée un mot de passe temporaire que le directeur doit remplacer à la connexion suivante.

**Fait** :
- **Dashboard** : section « Administrateurs » sur la fiche établissement (nom, identifiant, dernière connexion, statut, mention « réinitialisé par le support le… »), puis page de réinitialisation. Motif de 10 à 300 caractères et case « identité vérifiée par un canal indépendant (rappel au numéro officiel, courrier tamponné) » obligatoires, avec erreurs sous les champs. Le mot de passe temporaire n'est affiché qu'une fois, avec l'expiration (UTC) et les consignes de dictée (pas de SMS, WhatsApp ni courriel). Pages non mises en cache, aucun rejeu automatique (chaque envoi crée un nouveau mot de passe). Message clair si l'Api hébergée est en veille. Captures : `PLAN/RecuperationAssistee/`.
- **Api** : `POST api/etablissements/{id}/administrateurs/{utilisateurId}/reinitialisation-mot-de-passe`, protégé par la clé du dashboard (celle de la suspension) et la limite `dashboard-etablissements`. Réservé aux comptes portant le rôle système ADMINISTRATEUR (sinon 400). Mot de passe temporaire valable **24 h** (au lieu de 72 h). Toutes les sessions sont coupées (tampon de sécurité). L'entrée au journal d'audit de l'établissement porte l'opérateur et le motif, jamais le mot de passe.
- **Base** : colonne `reinitialise_par_support_le` (serveur + poste, Étape 16 de `MigrationsLocales` adaptée). Vue `dashboard_administrateurs` sans hash, tampon ni coordonnées : le rôle `dashboard_lecture` n'a toujours aucun droit sur la table `utilisateur` (testé).
- **Poste** : à la première connexion qui suit, bandeau « mot de passe réinitialisé par le support GénieSchool » ; libellé dédié dans le journal d'audit.

**Mise en service** : redéployer l'Api (migrations) **et** le dashboard sur Render. `ApiDashboardEtablissements__UrlBase` et `__CleSecrete` sont déjà posées pour la suspension.

**Chantier « mot de passe oublié » terminé** (lots 1 à 4). Idée encore ouverte : proposer la génération des codes de secours juste après l'amorçage d'un établissement.

## Vulnérabilités NuGet — ✅ Corrigées (2026-10-25, commit `bbfdc64`)

- **Poste (livré aux écoles)** : `System.Security.Cryptography.Xml` et `.Pkcs` 10.0.12, tirés par `Microsoft.AspNetCore.DataProtection.Extensions`. Cinq avis Microsoft de déni de service (CVE-2026-84008, -70162, -96958, -96959, -96960) : un fichier XML ou PKCS piégé fait planter ou geler le processus, sans fuite de données. Corrigé en 10.0.13 ; tous les paquets Microsoft du dépôt suivent ensemble.
- **Tests seulement** : SSH.NET 2023.0.0, via Testcontainers 3.10 (écriture de fichier arbitraire par SCP, jamais utilisé ici). Passage à Testcontainers 4.16 ; 10 fixtures adaptées au nouveau constructeur.
- **Vérification** : `dotnet list package --vulnerable --include-transitive` ne trouve plus rien, sur tous les projets. Tests : Domain 1080, Application 665, Persistence.Commun 6, Infrastructure 55, Api 98, Dashboard 53, Client 2614, Client.Data 212.
- **À faire au déploiement** : l'Api et le dashboard tournent sur l'image `aspnet:10.0`. Redéployer sur Render **en reconstruisant l'image**, pour obtenir le runtime corrigé.

## Api fermée par défaut — ✅ Terminé (2026-10-25, commit `6c3666c`)

Point 2 de la revue de sécurité du 2026-10-25. `FallbackPolicy` = utilisateur connecté : une action ajoutée sans attribut n'est plus ouverte à Internet. `ProtectionParDefautTests` vérifie que la politique existe, que les actions anonymes sont exactement les 6 portes prévues (connexion, code de secours, amorçage, licence, suspension, récupération assistée, chacune protégée par identifiants ou par clé du dashboard), et que toute autre action porte une exigence explicite. Aucun changement de comportement aujourd'hui. Api.Tests 101/101.

**Reste de la revue de sécurité** : (1) clé de la base locale en clair sous Linux/macOS, rangée à côté de la base : à protéger par le coffre de l'OS (décision attendue sur les OS cibles) ; (3) verrouillage du poste après inactivité, durée de « rester connecté » (30 jours) ; (4) comptes opérateurs nominatifs sur le dashboard, audit de l'envoi de fichiers.

## Conditions d'utilisation et politique de confidentialité — ✅ Écrans faits (2026-10-26, commit `2ccacf9`)

**Textes** : projets rédigés le 2026-10-25 (documents en ligne sur claude.ai, à faire relire par un juriste nigérien), recopiés dans `src/GenieSoft.Client/GenieSoft.Client/Juridique/`. Ils contiennent encore des passages entre crochets (identité de GénieSoft, tribunal, durées de conservation, sauvegardes, délai d'alerte) : **à compléter avant le pilote**. Loi citée : n° 2022-59 du 16 décembre 2022. L'hébergement est décrit sans nommer l'hébergeur ni le pays (« peut être situé hors du Niger ») ; l'école les connaîtra par son contrat.

**Fait** :
- Écran « Conditions d'utilisation » après la connexion et après le changement du mot de passe temporaire, tant que la version en vigueur (`2026-10-25`) n'est pas acceptée : texte complet qui défile, case « J'ai lu… et je les accepte » obligatoire, « Accepter et continuer » / « Refuser et se déconnecter », lien vers la politique, message clair en cas d'échec. Adapté aux téléphones. Si la vérification échoue, les conditions sont demandées quand même.
- Fenêtre de lecture des deux documents depuis l'écran de connexion (avant toute connexion), l'écran d'acceptation et Paramètres › Compte et sécurité.
- Acceptation enregistrée dans la base du poste (hors ligne), synchronisée ensuite ; le serveur n'accepte que la propre acceptation de celui qui pousse, en création seulement, et l'inscrit au journal d'audit (« Conditions d'utilisation acceptées »).
- Correctif au passage : les cases à cocher et boutons radio de toute l'application faisaient sortir un libellé long de l'écran au lieu de le passer à la ligne.

**Captures** : `PLAN/ConditionsUtilisation/`. **Tests** : Domain 1087, Application 671, Infrastructure 55, Api 101, Dashboard 53, Client 2640, Client.Data 212.

**Mise en service** : redéployer l'Api (migration). **Nouvelle version du texte** = changer `DocumentsLegauxClient.VersionConditionsUtilisation` (et la date affichée) : tout le monde réaccepte à la connexion suivante.

**Reste** : compléter les crochets et faire relire ; contrat établissement et convention de pilote (avec le nom de l'hébergeur et le pays) ; notice d'information des parents ; lettre à la HAPDP.

## Photos et fichiers des élèves — ⏸ À traiter plus tard (constaté le 2026-10-26)

Les photos d'élèves sont de simples fichiers JPG/PNG dans le dossier `photos` à côté de la base locale (dossier de l'application, sinon `%LOCALAPPDATA%\GenieSoft`). Seul leur nom est en base et synchronisé. Validation déjà correcte (5 Mo, vrai JPG/PNG, nom aléatoire, chemin piégé refusé).

**Problèmes** : (1) fichiers non synchronisés, donc absents des autres postes et perdus avec l'ordinateur ; (2) non chiffrés, contrairement à la base, alors qu'il s'agit de photos d'enfants ; (3) la politique de confidentialité dit « copie chiffrée », ce qui est faux pour ces fichiers. À vérifier : même schéma pour les documents des élèves et les justificatifs de dépenses.

**Proposé, dans l'ordre** : chiffrer les fichiers avec la clé de la base locale ; synchroniser les fichiers avec le serveur ; corriger la politique en attendant.

## Boutons Retour et boutons inertes — ✅ Corrigé (2026-10-27, commit `c58b30f`)

Signalé par l'utilisateur : des boutons « Retour » sans effet ou menant à une autre page. Inventaire de toutes les destinations de navigation (aucune clé inconnue) et de tous les boutons sans commande.

**Corrigé** : fiche classe (bouton retour inerte depuis l'origine) ; reçu (toujours vers la liste des élèves, même ouvert depuis Finances ou Documents) ; fiche élève (ouverte depuis Présences, retour vers la liste) ; certificat (« Retour à la fiche » ouvrait une fiche vide) ; portail élève (2 raccourcis d'emploi du temps inertes, branchés) ; portail parent (raccourci de reçu inerte, retiré). Mécanisme commun `OrigineNavigation`. Client.Tests 2650/2650.

**Signalé, non corrigé** : carte scolaire, même défaut que le certificat (zone du collègue, en cours) ; fiche classe et portail parent affichent encore des valeurs de démonstration figées quand le contexte manque (« 3ème A », « 40 / 45 élèves », « 120 000 / 180 000 ») ; l'écran « États limites » (démonstration, hors navigation réelle) a des boutons inertes.

## Fichiers et documents — point du 2026-10-27

- **Photos d'élèves** : ✅ réglé par le collègue (carte scolaire, lot 5) : dans la base chiffrée, synchronisées, normalisées 600 × 800 sans métadonnées GPS ; anciens fichiers repris puis effacés.
- **Documents des élèves, justificatifs de dépenses, documents générés** : aucun fichier stocké (liste de pièces fournies, référence en texte, documents recalculés). Si l'on joint un jour de vrais scans : stockage objet privé (Supabase Storage), pas la base.
- **Documents d'enseignant** : dans la base du serveur uniquement ; ✅ format et nom revérifiés par le serveur (commit `55351dc`).

## Anomalies de synchronisation — ✅ Corrigé (2026-10-27, commit `3ce63d9`)

Signalé : photos et cartes « table non supportée », acceptations des conditions « chacun ne peut enregistrer que sa propre acceptation ».

- **Table non supportée** : l'Api en ligne est plus ancienne que le poste (lot carte scolaire non redéployé). Le poste ne met plus ces lignes en quarantaine : elles attendent, et partent dès que l'Api est redéployée. Celles déjà bloquées repartent seules.
- **Acceptation d'une autre personne** : une connexion hors ligne ne renouvelait pas le jeton gardé, et la déconnexion ne l'effaçait pas. La synchro envoyait donc les changements d'une personne avec le jeton d'une autre. Désormais la synchro attend une connexion en ligne de la bonne personne, la déconnexion efface le jeton, et une acceptation attend son titulaire.
- **Même famille** : après un changement de mot de passe, la synchro gardait l'ancien jeton (révoqué) ; corrigé.
- **Reste** : une ligne de l'outbox ne garde pas son auteur ; les changements laissés par une personne partie sans synchroniser partent avec le jeton de la suivante (et ses droits).

## Rattachement d'un poste à son école — ✅ Terminé (2026-10-28, commits `76a1ece`, `cdc46c3`, `dc1e2f2`)

Avant : l'école créée au tableau de bord n'avait aucun moyen d'arriver sur le poste, sauf écrire son identifiant à la main dans `client.settings.json`.

- **Tableau de bord** : chaque école a un code de rattachement (ex. `K7PM-4XQ2`), affiché sur sa fiche et juste après sa création. Les écoles existantes en reçoivent un au prochain démarrage de l'Api.
- **Poste** : au premier lancement, s'il ne connaît pas son école, il demande ce code, montre l'école trouvée, puis s'y rattache après confirmation ; la connexion suit sans redémarrer.
- **Installateur** : `client.settings.json` (livré à côté du programme) ne contient plus que l'adresse de l'Api. L'école (`poste.json`) et les préférences vont dans le dossier de données, avec la base : tout ce qui est propre au poste est au même endroit, ce qui rend la suppression des données à la désinstallation simple.
- **Garde-fou** (`845d147`) : si la base du poste contient déjà les données d'une autre école (fichier `poste.json` effacé mais base gardée), le rattachement est refusé, sans rien modifier.
- **Sécurité** : le code ne donne que le nom de l'école, jamais un accès ; recherche anonyme limitée à 10 essais par 10 minutes et par IP.
- **Reste pour l'installateur** : dossier de données propre à chaque compte Windows (`%LOCALAPPDATA%\GenieSoft`), question « supprimer aussi les données ? » à la désinstallation.
- Captures : `PLAN/RattachementPoste/`.

## Tour de sécurité avant l'installateur — ✅ Terminé (2026-10-28, commit `7d287f9`)

- **Clé de la base** : Data Protection écrivait les clés du trousseau en clair à côté de la base ; copier le dossier de données suffisait à lire tous les élèves. Sous Windows, le trousseau est désormais scellé au compte Windows (DPAPI, `Client.Data/TrousseauClesPoste`). La clé d'un poste existant y passe sans perte, puis l'ancien trousseau est supprimé. La session « rester connecté » suit la même règle (l'utilisateur se reconnecte une fois).
- **Dossier de données** : un nouveau poste range toujours ses données dans `%LOCALAPPDATA%\GenieSoft`, jamais à côté du programme, même lancé en administrateur à la fin de l'installation. Un poste dont la base est déjà à côté du programme la garde.
- **Adresse de l'Api** : `client.settings.json` refuse une adresse en `http://` (sauf `localhost`, pour le développement).
- **Manifeste** : le programme se lance toujours avec les droits de l'utilisateur (`asInvoker`).
- **Déjà correct** : aucun secret serveur dans le dépôt, certificats HTTPS toujours vérifiés, photos et signatures dans la base chiffrée.
- **Reste pour l'installateur** : certificat de signature de code (SmartScreen, antivirus), installation dans Program Files, mises à jour en HTTPS vérifiées.

## Installateur Windows — 🟡 Écrit, à compiler et essayer sous Windows (2026-10-28, commit `4413bac`)

- `installeur/GenieSchool.iss` (Inno Setup 6) et `installeur/construire-installeur.ps1` : publication autonome win-x64 (230 Mo, sans .NET à installer), Program Files, `client.settings.json` avec l'Api en https, raccourcis menu Démarrer et bureau, lancement final avec les droits de l'utilisateur.
- Désinstallation : question « supprimer aussi les données de ce compte Windows ? » (Non par défaut).
- Signature de code facultative (`-CertificatPfx`), en attente de l'achat d'un certificat.
- Vérifié ici : la publication win-x64 (moteur SQLCipher présent, aucune donnée de développement embarquée). Pas vérifié : la compilation Inno Setup et le script PowerShell (Windows uniquement).
- Reste : mises à jour automatiques (aujourd'hui, réinstaller la nouvelle version par-dessus).

## Données de démonstration pour une école paramétrée — ✅ (2026-11-03)

- `scripts/seed-demo-epp-aigle.sh` (modules dans `scripts/seed-demo/epp-aigle.sh`), pensé pour la démo d'EPP AIGLE : lit l'année, les périodes, les niveaux, les filières, les statuts, les types d'évaluation, les frais et les tarifs de l'école sans rien modifier, puis crée une classe par niveau (si l'année n'en a pas), les matières et coefficients manquants, des formateurs `FORM-xx`, ~50 élèves `EPPA26-xxx` avec tuteurs et inscriptions, deux devoirs verrouillés par matière et les bulletins de la période en cours, les échéanciers (réductions de 25 % et 10 % avec motif), des paiements soldés et partiels et des impayés, une session par examen associé à un niveau.
- Vérifié sur l'Api locale avec une école paramétrée comme EPP AIGLE : 622 créations, 0 échec ; relancé sur la même école : 0 création, 0 doublon.
- 2026-11-04 : crée une classe pour chaque niveau qui n'en a pas, même si l'école a déjà des classes (avant, une seule classe existante recevait les 50 élèves).
- Limites : le salaire prévu des formateurs n'a pas de route Api (il passe par la synchronisation), à saisir sur le poste ; aucune session d'examen si aucun niveau n'est associé à un examen.

## Conduite automatique sur le bulletin — ✅ (2026-11-06)

- Demande de Sidikou après essai : la conduite doit apparaître seule, sans créer de matière, dans la zone grisée juste au-dessus du TOTAL. Commits `12a8b17` à la mise à jour des journaux.
- Avec une note de conduite par défaut, le moteur donne à chaque élève une conduite à part (`ResultatEleveCalcul.Conduite`), comptée dans le total avec le coefficient de l'école (nouveau réglage `CoefficientConduite`, vide = 1). Une matière Conduite et ses évaluations sont alors écartées. Sans note dans les matières, pas de moyenne : la conduite seule n'en fait pas une.
- Bulletin : ligne grisée « CONDUITE » au-dessus de TOTAL à l'écran, en mise en page professionnelle et dans les deux exports Word (« note par défaut de l'école » ou « fixée au conseil de classe »).
- Serveur : synthèses avec le coefficient (la conduite n'entre pas dans les moyennes par matière, que la génération des bulletins exige avec un coefficient de niveau) ; poussée refusée pour un coefficient hors de 0 (exclu) à 20.
- Migrations serveur et poste `CoefficientConduite` (**39 migrations locales attendues**).
- Limites : les lignes enregistrées du bulletin serveur (`LigneBulletin`) n'ont pas de ligne Conduite, la moyenne générale enregistrée la compte ; un poste pas encore mis à jour calcule l'ancienne façon jusqu'à sa mise à jour.

## Note de conduite par défaut — ✅ (2026-11-06)

- Spec `docs/superpowers/specs/2026-11-06-conduite-par-defaut-design.md`, plan `docs/superpowers/plans/2026-11-06-conduite-par-defaut.md`, commits `7fbbb95` à `fadaeac`.
- Un seul réglage pour l'école (Paramètres › Académique › Règles), vide = comportement d'avant. Rempli : la matière Conduite vaut la note du conseil de classe (plafonnée au défaut), sinon le défaut ; les évaluations de conduite ne comptent plus.
- Conseil de classe : baisse seulement, motif obligatoire, tracée au journal d'audit ; absences non justifiées et sanctions de la période affichées, aucune baisse automatique.
- Même calcul sur le poste (aperçu, impression) et sur le serveur (synthèses) ; le serveur refuse à la poussée une note hors bornes, une baisse sans motif, une note sans défaut d'école, un défaut hors de 0 à 20.
- Limite : il faut une matière Conduite avec un coefficient dans chaque niveau, le réglage ne la crée pas.

## Salaires des enseignants — ✅ (2026-11-03)

- Spec `docs/superpowers/specs/2026-11-03-salaires-enseignants-design.md`, plan `docs/superpowers/plans/2026-11-03-salaires-enseignants.md`, commits `7ca7373` à `affbc13`.
- Salaire prévu par enseignant, mensuel ou horaire (table `remunerationenseignant`, une ligne par enseignant). Paiement = dépense de la catégorie système « Salaires des enseignants », avec l'enseignant, le mois payé et les heures.
- Écrans : carte « Rémunération » de la fiche enseignant, onglet « Salaires » de Finances, modale « Payer le salaire » (montant proposé, confirmation si le mois est déjà payé).
- Droits : voir avec `depense.consulter`, définir et payer avec `depense.creer` ; le salaire prévu ne descend pas sur les autres postes ; le serveur rejoue les règles au push (montant, mode, cohérence catégorie / enseignant / mois, heures de 0 à 400).
- Limites : pas de « reste » pour un salaire horaire ; deux postes hors ligne peuvent payer deux fois le même mois (affiché « Trop payé », corrigé en annulant une dépense) ; préexistant, un compte `depense.annuler` peut pousser la modification d'autres champs d'une dépense.

## Enseignant : n° de carte d'identité et années d'expérience — ✅ (2026-11-02)

- Deux champs facultatifs à la création et à la modification, affichés sur la fiche. Le numéro (50 caractères au plus) ne descend que vers les comptes qui créent ou modifient un enseignant ; l'expérience va de 0 à 60 ans.
- Au push : un compte qui n'a que « enseignant.desactiver » ne change plus que le statut actif (avant, il pouvait réécrire tout le profil) ; les deux valeurs sont revérifiées.
- Suite : salaires des enseignants, ci-dessous.

## Fusion de la deuxième série de corrections d'audit — ✅ (2026-10-31)

- Fusion `9075db3`, un conflit de test réglé ; libellés des 3 nouvelles actions de connexion ajoutés au journal d'audit.

## Y11 et verrouillage après inactivité (S-2) — ✅ (2026-10-31)

- Y11 : une saisie ne part qu'avec le jeton de son auteur. Reste : si l'auteur ne revient jamais, ses saisies restent sur le poste ; rien ne permet encore de les reprendre.
- S-2 : verrouillage après 15 minutes sans geste. Non vu dans l'application lancée.

## Fusion des corrections d'audit du collègue — ✅ (2026-10-31)

- Fusion sans conflit (`f44ebdb`) ; test du dossier d'impression réaligné sur W4 (profil local).

## Messages de serveur injoignable — ✅ (2026-10-31)

- Vérification du poste, connexion et synchronisation manuelle n'accusent plus le réseau du poste quand le serveur ne répond pas.
- ✅ « Poste bloqué » et « Établissement suspendu » : bouton « Retour à la connexion ».
- ✅ Assignation des frais : tarif résolu pour chaque période cochée ; une période sans tarif ou des tarifs différents vident le montant pré-rempli et le disent.

## Audit de sécurité d'avant le pilote — en cours (2026-10-30)

- Rapport : 1 constat élevé, 4 moyens, 5 faibles, 5 réglages Render à vérifier.
- ✅ S-1 : la synchronisation refuse un lien vers une fiche d'une autre école (clés étrangères du schéma + liens non déclarés), à la création comme à la modification ; garde-fou par test.
- ✅ S-5 : le tableau de bord lit l'adresse réelle derrière les trois relais de Render (`Relais:Nombre` = 3) ; à vérifier sur Render dans le journal d'un échec de connexion.
- ⏳ S-2 verrouillage d'inactivité, S-3 empreintes des mots de passe sur les postes, S-4 synchro enseignant par classe, S-6 à S-10 faibles.

## Relecture du lot Enseignant et Comptable — ✅ (2026-10-30, `e428fa5`)

- Lot `d515639` relu : synchro descendante filtrée par droit, lien compte–fiche imposé par le serveur, périmètre revérifié au push.
- ✅ Corrigé à la poussée : un enseignant ne valide plus lui-même une évaluation et ne modifie plus une évaluation soumise ou validée ; notes d'une évaluation verrouillée ou annulée réservées à la direction ; appréciations, historique des présences et journal des notes contrôlés contre le périmètre.
- ⏳ Ouvert : la synchro descendante ne filtre pas par classe ; un enseignant reçoit les notes, présences et bulletins de toute l'école.
- ✅ Boutons d'écriture masqués sur dix écrans de plus (`fef9134`) : fiche classe, emploi du temps, matières, stages, documents, examens, génération des bulletins, modèles de bulletin, comptes utilisateurs.
- ✅ Certificat de scolarité (écran Documents) et export des bulletins d'une classe (Notes) : PDF, Word et Imprimer ne faisaient rien depuis le menu d'une ligne ; corrigé.

## Audit de sécurité général — ✅ (2026-10-28, vérifié sur Render)

- Sain : routes fermées par défaut (10 portes anonymes, clé secrète + limite de débit), aucun secret de production dans le dépôt, Render en mode production, aucun paquet vulnérable, mots de passe de 12 caractères en PBKDF2 avec verrouillage.
- ✅ Corrigé : rôles et droits refusés à la synchronisation ; lignes système non modifiables ; paiements, reçus et synthèses financières exigent `paiement.creer` ; paiement et reçu jamais modifiés depuis un poste.
- ✅ Étape 3 : synchronisation fermée par défaut (`1fac2b4`, `4997dda`, `2a64aae`, `fd16acb`) — une décision écrite par table, imposée par un test ; gardes locales sur élève, enseignant, appel, présence, paiement.
- ✅ Étape 4 : limite de débit par adresse réelle derrière les relais (`6c7c431`), réglage `Relais:Nombre` = 3 sur Render (relevé sur le serveur réel : Cloudflare, répartiteur, relais local).
- ✅ Boutons d'écriture masqués sans le droit (6 écrans, 13 boutons) ; Présences : bandeau « Consultation seule ».
- ✅ Vérifié sur Render le 2026-10-28 (`03915db` déployé) : `GET api/diagnostic/adresse` avec `X-Forwarded-For: 1.2.3.4` renvoie l'adresse publique du poste (égale à `api.ipify.org`), `enTeteRestant` = `1.2.3.4` (ignorée), environnement Production. À refaire à chaque changement d'hébergement.

## Tour de sécurité des règles académiques — ✅ (2026-10-28)

- Lot `e404945` (règles académiques, matricule automatique) relu : sain, sauf deux droits que le serveur ne revérifiait pas à la poussée.
- Corrigé dans `PousserChangementsHandler` : justification d'une présence → `presence.justifier` ; modification de l'établissement → `etablissement.modifier` ou `etablissement.signature_gerer`.
- Assumé : capacité des classes et délai de justification contrôlés sur le poste seulement (un poste hors ligne pousse parfois des jours après) ; blocage des bulletins impayés appliqué dans l'application.

## Guide d'utilisation — ✅ Terminé (2026-10-28, commit `92834ce`)

- Un seul texte, `Aide/guide-utilisation.md`, en 8 chapitres par tâche (premiers pas, direction, secrétariat, comptabilité, enseignants et vie scolaire, fin de période, hors ligne, en cas de problème).
- Dans l'application : fenêtre « Guide d'utilisation » (sommaire + chapitre), depuis le menu de l'utilisateur et l'écran de connexion. Capture : `PLAN/GuideUtilisation/`.
- 2026-10-28 : mis à jour pour les règles académiques et le matricule automatique (`e404945`).
- En PDF (A4, 17 pages) : `installeur/generer-guide-pdf.sh`, livré par l'installateur avec un raccourci du menu Démarrer.
- Reste : le contact GénieSoft à compléter (chapitre 8, comme dans les conditions d'utilisation) ; captures d'écran dans le PDF ; portails parent et élève non décrits (encore en maquette).

