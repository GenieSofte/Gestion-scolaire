# Lot 3d du sous-projet 3 : reconstruire l'écran Finances sur le local — conception

**Statut** : conception validée en dialogue avec l'utilisateur (2026-09-20).

## Contexte

Sous-projet 3 (branchement des ViewModels sur des repositories locaux), après les lots 3a (Fondation + Élèves), 3b (Classes, Enseignants, Matières, Présences, Tableau de bord, Utilisateurs, Inscriptions + 4 entités de référence) et 3c (reconstruction de l'écran Notes), tous terminés et fusionnés.

**Groupes candidats restants, passés en revue avant de choisir celui-ci** (voir la spec du sous-projet, section 4, et la revue ad hoc faite au début de ce lot) :
- **Documents** (Bulletin/CarteScolaire/Certificat/Recu) — **écarté** : les 4 écrans ont le même défaut que les écrans "Fiche" déjà exclus (un seul enregistrement fictif figé, aucun constructeur paramétré, aucune navigation avec passage de paramètre pour le résoudre).
- **Portails** (Élève/Parent) — **écarté** : même défaut, plus un problème supplémentaire (aucun lien session→élève/parent n'existe encore dans le client).
- **Divers/Admin** — `EtatsViewModel` et `TableauDeBordEnseignantViewModel` sont des coquilles vides (contenu 100 % XAML statique, rien à câbler) ; `Examens`/`JournalAudit` nécessiteraient des concepts entièrement nouveaux côté domaine ; `Statistiques`/`Parametres` restent des candidats valables pour un lot futur.
- **Auth restant** (MotDePasseOublie/PremiereConnexion) — pas de défaut Fiche, mais nécessite l'ajout d'une vraie capacité de changement de mot de passe côté service d'authentification (hors périmètre de ce lot).
- **Finances** — retenu pour ce lot.

**Vérifié directement dans le code avant conception** : `FinancesViewModel` (`src/GenieSoft.Client/GenieSoft.Client/ViewModels/Finances/FinancesViewModel.cs`) n'a qu'un constructeur sans paramètre ; sa collection `Lignes` (`ObservableCollection<PaiementLigne>`) est entièrement construite par une méthode `private static ConstruireLignes()` avec 10 lignes inventées. Le type `PaiementLigne` (fichier séparé, pas imbriqué) porte un enum propre à l'écran, `StatutPaiement { AJour, EnRetard, Impaye }`, explicitement documenté comme ne correspondant à aucun enum du domaine. Seules deux commandes existent (`RetirerFiltreStatut`, `AnnulerSelection`) — tout le reste de l'écran (recherche, tri, bouton d'en-tête "Enregistrer un paiement", actions par ligne, actions groupées, pagination) est visuel et non câblé. Même ampleur que Notes au lot 3c : une reconstruction réelle, pas un simple recâblage comme aux lots 3a/3b.

**Ce qui existe déjà côté serveur/domaine, vérifié directement, rien à construire de ce côté** : les entités `Paiement`, `Echeancier`, `Recu`, `SyntheseFinanciereEleve`, `ModePaiement` existent toutes, avec leurs interfaces domaine, leurs implémentations EF, un CQRS complet côté `GenieSoft.Application` (`Paiements/Commands/CreerPaiement`, `Paiements/Queries/ObtenirPaiements`, `Echeanciers/Commands/CreerEcheancier`, `Echeanciers/Queries/ObtenirEcheanciers`, `ModesPaiement/Commands/CreerModePaiement`, `ModesPaiement/Queries/ObtenirModesPaiement`, `SynthesesFinancieres/Queries/ObtenirSynthesesFinancieres`), des contrôleurs Api (`api/paiements` avec GET/POST, permissions `paiement.consulter`/`paiement.creer`), et sont déjà enregistrées dans `EntitesSynchronisables` (fait au sous-projet 2, lot Finances — aucune migration ni changement de registre nécessaire ici).

`CreerPaiementCommand` porte déjà toute la logique métier à mirroriser côté client : validation de l'existence de l'élève/l'échéancier/le mode de paiement, application du paiement sur l'échéancier (`Echeancier.AppliquerPaiement`, qui refuse un surpaiement — montant > solde restant), création du `Paiement` et du `Recu` liés, recalcul de `SyntheseFinanciereEleve`. Les signatures exactes de chaque étape (constructeurs, méthodes de mutation, génération du numéro de reçu) seront revérifiées directement dans le code au moment d'écrire le plan, pas supposées ici.

**Ce qui manque entièrement côté client** : aucune interface `Client.Services` ni DTO n'existe pour `Paiement`/`Echeancier`/`ModePaiement`/`Recu` — seul le côté synthèse financière agrégée a une plomberie client (voir ci-dessous). Comme pour Notes au lot 3c, ce lot part de zéro côté `Client.Services` pour ces entités, avec un contrat serveur déjà stable à mirroriser.

**Décalage à résoudre, pas seulement un branchement** : le statut affiché à l'écran (`StatutPaiement.AJour/EnRetard/Impaye`, propre à l'écran) ne correspond à aucun enum du domaine — le domaine calcule déjà un vrai statut par élève, `StatutPaiementEleve { AJour, Partiel, EnRetard, Solde }`, recalculé automatiquement par le serveur après chaque paiement. **Décision validée** : adopter directement l'enum du domaine pour l'affichage (cast 1:1, même patron que `StatutPaiementEleveApi` déjà utilisé pour le tableau de bord depuis le lot 3b) plutôt que de conserver le vocabulaire actuel de l'écran — le badge affichera donc À jour/Partiel/En retard/Soldé, pas le vocabulaire actuel.

## Architecture

### 1. Couche repositories/services (nouvelle)

Quatre entités, chacune suivant le patron déjà posé aux lots 3a/3b/3c (`Local<Entité>Repository` dans `GenieSoft.Client.Data`, implémentant `GenieSoft.Domain.Interfaces.I<Entité>Repository` en miroir exact de l'`Ef<Entité>Repository` serveur ; `Service<Entité>Local` dans `GenieSoft.Client/Services/`, implémentant une nouvelle interface `Client.Services.I<Entité>Repository` à créer, composant le repository local) :

- **`ModePaiement`** — entité de référence hybride (système/établissement, même patron que `TypeEvaluation` du lot 3c et `StatutEnseignant` du lot 3b : filtre `m.EtablissementId == null || m.EtablissementId == etablissementId`). Pas d'écran propre — sert uniquement le menu déroulant "Mode de paiement" du formulaire. Interface lecture seule :
  ```csharp
  public interface IModePaiementRepository
  {
      Task<IReadOnlyList<ModePaiementApiDto>> ObtenirModesPaiementAsync(CancellationToken ct);
  }
  public sealed record ModePaiementApiDto(Guid Id, string Code, string Libelle, bool Systeme);
  ```

- **`Echeancier`** — lecture seule dans ce lot (pas de création d'échéancier, voir "Hors périmètre"). Sert à : (a) déterminer la date d'échéance à afficher par élève dans le tableau principal (la plus proche échéance non soldée), (b) peupler le menu déroulant "quel échéancier payer" du formulaire, filtré aux échéanciers non soldés de l'élève sélectionné.
  ```csharp
  public interface IEcheancierRepository
  {
      Task<IReadOnlyList<EcheancierApiDto>> ObtenirEcheanciersAsync(CancellationToken ct);
  }
  public sealed record EcheancierApiDto(
      Guid Id, Guid EleveId, Guid TypeFraisId, Guid PeriodeFraisId,
      decimal MontantTotal, DateTime? Echeance, decimal MontantPaye, decimal Solde, StatutEcheancierApi Statut);
  ```
  `ObtenirEcheanciersAsync` retourne tous les échéanciers de l'établissement (même patron que `ObtenirNotesAsync` au lot 3c — aucun filtre serveur par élève n'existe côté Api) ; le filtrage par élève se fait côté client. L'ordre exact de l'enum `StatutEcheancier` du domaine sera vérifié au moment d'écrire le plan avant de déclarer `StatutEcheancierApi`, même précaution que pour tous les enums déjà câblés.

- **`Paiement`** — cœur de ce lot, lecture + création. Interface :
  ```csharp
  public interface IPaiementRepository
  {
      Task<IReadOnlyList<PaiementApiDto>> ObtenirPaiementsAsync(CancellationToken ct);
      Task<Guid> CreerPaiementAsync(CreerPaiementApiRequest requete, CancellationToken ct);
  }
  public sealed record PaiementApiDto(
      Guid Id, Guid EleveId, Guid EcheancierId, decimal Montant, DateTime DatePaiement,
      Guid ModePaiementId, string? ReferenceTransaction, Guid? RecuId);
  public sealed record CreerPaiementApiRequest(
      Guid EleveId, Guid EcheancierId, decimal Montant, DateTime DatePaiement,
      Guid ModePaiementId, string? ReferenceTransaction);
  ```
  `CreerPaiementAsync` doit reproduire fidèlement les étapes de `CreerPaiementHandler` (charger l'échéancier, appliquer le paiement dessus, créer le `Paiement`, générer et créer le `Recu` lié, recalculer/mettre à jour `SyntheseFinanciereEleve`) — contrairement à un simple `Ajouter` sur une seule entité comme dans les lots précédents, cette opération touche 3-4 entités dans une seule transaction locale. Le mécanisme de génération du numéro de reçu (actuellement un paramètre d'entrée de `CreerPaiementCommand` côté serveur, donc généré par l'appelant) sera étudié et fixé au moment d'écrire le plan — une convention simple (horodatage + compteur, ou GUID court) sera proposée si aucune règle serveur canonique n'est trouvée à mirroriser.

- **Réutilisé tel quel, déjà existant** : `ISyntheseFinanciereRepository`/`ServiceSynthesesFinancieresLocal` (déjà local depuis le lot 3b) — pour les 3 `StatCard` d'en-tête et pour les colonnes "Payé/Dû", "Solde", "Statut" du tableau principal (correspondance quasi directe avec `SyntheseFinanciereApiDto`, qui expose déjà `TotalDu`/`TotalPaye`/`SoldeRestant`/`StatutPaiement`).

**Réutilisé tel quel, déjà local depuis les lots 3a/3b/3c** : `ServiceElevesLocal`, `ServiceInscriptionsLocal`, `ServiceClassesLocal` (résoudre Nom/Matricule/Classe par élève pour le tableau principal).

**`Recu` : repository local sans façade publique.** `CreerPaiementAsync` doit créer un `Recu` en plus du `Paiement` (miroir de `CreerPaiementHandler`) — un `LocalRecuRepository` (`GenieSoft.Client.Data`, même patron `Ef*Repository`) est donc bien créé dans ce lot, mais **composé en interne par `ServicePaiementsLocal` uniquement**, sans interface `Client.Services.IRecuRepository` ni DTO exposés : aucun écran de ce lot n'a besoin de lire ou lister des reçus (voir "Hors périmètre" — "Voir le reçu" reste inerte).

### 2. Flux de l'écran (reconstruit)

Remplace le contenu de `FinancesViewModel`/`FinancesView.axaml` :

1. **Tableau principal** : une ligne par élève (comme aujourd'hui), construite en joignant `ServiceSynthesesFinancieresLocal.ObtenirSynthesesFinancieresAsync()` (Payé/Dû/Solde/Statut) avec `ServiceElevesLocal`/`ServiceInscriptionsLocal`/`ServiceClassesLocal` (Nom/Matricule/Classe) — même patron de jointure que `NotesViewModel`. La colonne "Échéance" est calculée côté client à partir de `ServiceEcheanciersLocal.ObtenirEcheanciersAsync()`, filtré par élève, en prenant la plus proche date non soldée.
2. **`PaiementLigne` reconstruit** : `PayeDuLibelle`/`SoldeLibelle` deviennent des propriétés calculées à partir des vrais `decimal` (`TotalPaye`, `TotalDu`, `SoldeRestant`) plutôt que des chaînes stockées ; `Statut` devient `StatutPaiementEleveApi` (cast direct, ordre confirmé) et son affichage (libellé/couleur du badge) est mis à jour pour refléter les 4 valeurs réelles du domaine (À jour/Partiel/En retard/Soldé) au lieu du vocabulaire actuel à 3 valeurs.
3. **Formulaire "Enregistrer un paiement"**, deux points d'entrée ouvrant le même formulaire :
   - **Action par ligne** (menu déroulant d'un élève précis) : l'élève est déjà déterminé, le formulaire s'ouvre directement sur le choix de l'échéancier à payer.
   - **Bouton d'en-tête** (global) : ajoute d'abord un champ de sélection d'élève (`ComboBox` recherchable, même patron que les menus élève déjà existants ailleurs), puis la même suite de champs.
   Champs : échéancier (dépend de l'élève choisi, ne liste que les échéanciers non soldés via `ServiceEcheanciersLocal`), montant, mode de paiement (`ServiceModesPaiementLocal`), date, référence de transaction (optionnelle). Validation avant soumission : montant > 0 et ≤ solde restant de l'échéancier sélectionné (miroir de la règle serveur qui refuse un surpaiement) — appel à `ServicePaiementsLocal.CreerPaiementAsync` à la soumission.
4. Après un enregistrement réussi, rafraîchir le tableau principal (les colonnes Payé/Dû/Solde/Statut/Échéance de la ligne concernée doivent refléter le nouveau paiement).

**Restent inertes, sans changement par rapport à aujourd'hui** : recherche, tri, pagination (déjà purement visuels sur d'autres écrans liste), "Envoyer un rappel", "Exporter" (aucune capacité serveur correspondante, non demandée).

### 3. Hors périmètre explicite de ce lot

- **"Voir le reçu"** (action par ligne) — ouvrirait l'écran `RecuViewModel`, qui a le même défaut que les écrans Fiche déjà exclus (un seul enregistrement figé, aucune navigation avec passage de paramètre). Reste un bouton inerte, comme les 4 fiches de Documents.
- **"Envoyer un rappel" / "Exporter"** — aucune capacité serveur, non demandées.
- **Création/modification d'`Echeancier`** — lecture seule dans ce lot ; un échéancier doit déjà exister (créé via l'Api directement en attendant, ou dans un lot futur admin/Parametres).
- **Annulation d'un `Recu`** (`Recu.Annuler` existe côté domaine) — hors périmètre, aucun bouton ne le déclenche à l'écran aujourd'hui.
- **Écrans "Fiche", Documents (4 fiches), Portails, Emploi du temps** — toujours hors périmètre de tout le sous-projet 3.

### 4. Tests

Même patron que les lots précédents : tests unitaires TDD sur chaque nouveau `Local*Repository` (`LocalModePaiementRepositoryTests`, `LocalEcheancierRepositoryTests`, `LocalPaiementRepositoryTests`), plus toute validation de bornes manquante sur `Paiement`/`Echeancier` par rapport à la config EF/au validateur serveur ajoutée dès l'écriture du repository (éviter une 4ᵉ récurrence du bug de validation déjà trouvé 3 fois aux lots 3a/3b/3c). Une preuve bout-en-bout dans `SynchronisationBoutEnBoutTests.cs` : semer un élève + échéancier + mode de paiement via HTTP, enregistrer un paiement via le repository local, vérifier que l'échéancier/la synthèse financière/le reçu sont cohérents et survivent à une synchronisation croisée. Vérification manuelle interactive du formulaire de paiement avant de considérer la tâche UI terminée, en plus des tests automatisés — même limite assumée et signalée qu'au lot 3c (agent sans outil GUI).

## Hors périmètre de ce sous-projet (rappel, hérité)

Voir `docs/superpowers/specs/2026-09-19-branchement-viewmodels-repositories-locaux-design.md` pour la liste complète des exclusions du sous-projet 3 dans son ensemble (rafraîchissement JWT, écran Conflits, flux de premier lancement, écrans Fiche, Emploi du temps, Documents, Portails).
