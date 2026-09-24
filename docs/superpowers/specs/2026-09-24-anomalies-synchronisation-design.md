# Anomalies de synchronisation (V1 : Conflits) — nouvel écran

**Statut** : conception validée en dialogue avec l'utilisateur (2026-09-24).

## Contexte

Recommandation déjà actée en RAPPORT.md §8.3/§10.4 : fusionner en un seul écran « Anomalies de
synchronisation » la visibilité des conflits (`JournalConflit`) et de la quarantaine
(`ChangementSortant`, outbox local). Jamais conçu ni construit — coquille à créer entièrement.

**Vérifié dans le code avant conception** :
- **Conflits — déjà 100 % fonctionnel côté serveur, jamais côté client.**
  `GET /api/journaux-conflit` (filtre optionnel par `StatutConflit`) et
  `POST /api/journaux-conflit/{id}/changer-statut` existent et sont protégés par permissions
  (`journal_conflit.consulter`/`journal_conflit.changer_statut`). `JournalConflitDto(Id, NomTable,
  EnregistrementId, AppareilSource1Id, AppareilSource2Id, DonneesConflit, Statut, DetecteLe,
  ResoluLe, ResoluParId)`. `StatutConflit` : `Detecte`, `EnAnalyse`, `Resolu`, `Ignore`. `JournalConflit`
  est même déjà dans `EntitesSynchronisables` (synchronisé vers la base locale), mais aucun
  `LocalJournalConflitRepository` n'existe côté `Client.Data` (territoire de Sidikou) — ce lot reste
  donc HTTP pour cette V1, comme Documents/Tableau de bord Enseignant à leurs débuts.
- **Quarantaine — bloquée, décision de portée actée avec l'utilisateur.** `ChangementSortant`
  (`Client.Data`, table `changement_sortant`) porte déjà `EnQuarantaine`/`DateQuarantaine`/
  `NbTentatives`/`DerniereErreur`, et son `DbSet` existe dans `GenieSoftLocalDbContext`, mais **aucun
  repository ne l'expose** (ni HTTP — cette table n'est jamais envoyée au serveur par design, ni
  local — pas de `LocalChangementSortantRepository`). Créer ce repository est dans `Client.Data`,
  hors de la zone de l'utilisateur. **Décision actée** : cette V1 couvre uniquement les Conflits ; la
  Quarantaine sera ajoutée dès que Sidikou aura livré ce petit repository (signalé comme demande
  ponctuelle, pas un blocage du reste du lot).

## Architecture

### 1. Nouvel écran, nouvelle entrée sidebar

- `src/GenieSoft.Client/GenieSoft.Client/Services/IJournalConflitRepository.cs` +
  `ServiceJournauxConflit.cs` (HTTP, patron `ServiceApiBase` déjà éprouvé ~15 fois) :
  `ObtenirConflitsAsync(StatutConflit? filtre, ct)` → `IReadOnlyList<JournalConflitApiDto>`,
  `ChangerStatutAsync(Guid id, StatutConflit nouveauStatut, ct)`.
- `AnomaliesSynchronisationViewModel`/`AnomaliesSynchronisationView.axaml` (nouveau,
  `Client/ViewModels`/`Client/Views`, namespace plat comme la majorité des écrans de ce client).
  Charge la liste au constructeur (patron double constructeur), expose un filtre par statut (chips
  « Tous »/« Détectés »/« En analyse »/« Résolus »/« Ignorés »), une commande `ChangerStatut(Guid id,
  StatutConflit nouveauStatut)` par ligne (boutons « Résoudre »/« Ignorer » visibles seulement pour un
  conflit `Detecte`/`EnAnalyse`).
- `MainViewModel._ecranParCleNav["anomalies-synchronisation"]` + entrée sidebar dans le groupe
  « Système » (`AppShell.cs`, aux côtés d'Utilisateurs/Paramètres) — icône `IconAlertTriangle` (déjà
  utilisée pour les items « attention » ailleurs dans ce client, cohérente ici).
- Pas de navigation paramétrée entrante : cet écran n'est jamais atteint depuis une fiche, il apparaît
  directement dans la sidebar comme Journal d'audit/Statistiques.

### 2. Présentation d'une ligne

`AnomalieConflitLigne(Guid Id, string TableAffichee, string EnregistrementIdAffiche, string
StatutAffiche, string DetecteLeAffiche, string? ResoluLeAffiche)` — `TableAffichee` : une table de
correspondance `nom_table` (snake_case Postgres) → libellé français (ex. `"eleve"` → « Élève »,
`"note"` → « Note ») ; toute table absente de cette table de correspondance affiche `NomTable` tel
quel (collapse honnête, pas d'exception). `DonneesConflit`/`AppareilSourceXId` **ne sont pas affichés**
en V1 — champ technique brut (JSON), pas de valeur ajoutée sans un écran de comparaison dédié, hors
périmètre.

### 3. Actions

- « Résoudre » → `ChangerStatutAsync(id, Resolu, ct)`. « Ignorer » → `ChangerStatutAsync(id, Ignore,
  ct)`. Recharge la ligne concernée après succès (pas un rechargement complet de la liste).
- Aucune action de type « voir le détail »/« comparer les deux versions » en V1 — le besoin réel
  (résoudre manuellement un conflit de données) demanderait un écran de comparaison par table, hors
  périmètre explicite de cette première version qui couvre la **visibilité**, pas la résolution
  assistée.

## Tests

- TDD sur le filtrage par statut, la table de correspondance des noms de table, et la commande de
  changement de statut (succès/échec `AppelApiEchoueException`).
- Pas de test dédié sur la simple transcription XAML.

## Hors périmètre (explicite)

- Quarantaine (`ChangementSortant`) — attend un `LocalChangementSortantRepository` côté Sidikou.
- Affichage/comparaison du contenu JSON d'un conflit (`DonneesConflit`).
- Repository local pour les conflits — reste HTTP jusqu'à ce que Sidikou livre
  `LocalJournalConflitRepository` (entité déjà synchronisée, juste le repository manque).

## État

**Statut** : conception validée, rien implémenté à l'écriture de cette spec — le plan d'implémentation
suit (`writing-plans`).
