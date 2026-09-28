# Tableau de bord Enseignant — conception

**Statut** : conception validée en dialogue avec l'utilisateur (2026-09-23).

## Contexte

Suite de la feuille de route hors-ligne de RAPPORT.md (§8.3/§9.2/§14.5), après la Phase 3
(indicateur hors-ligne + catalogue d'erreurs, fusionnée). Le seul chantier encore recommandé comme
réellement indépendant de Sidikou pour l'utilisateur : « Etats / Tableau de bord Enseignant »
(§9.2 : « Coquilles vides — brainstorming produit avant tout code »).

**Correction faite avant conception** : « Etats » et « Tableau de bord Enseignant » ne sont **pas**
liés. RAPPORT.md les mentionne côte à côte uniquement parce que les deux fichiers sont des
« coquilles vides » (21 et 23 lignes), pas parce qu'ils partagent un sujet. `EtatsViewModel.cs`/
`Views/Etats/EtatsView.axaml` sont un catalogue de référence QA interne (5 onglets démontrant des
états d'UI génériques : vide/chargement/erreur/hors-ligne/accès refusé), explicitement documentés
« écran de RÉFÉRENCE, pas un écran métier », sans item de sidebar, sans rapport avec les
enseignants. Hors périmètre de cette conception.

**Vérifié dans le code avant conception** :
- `TableauDeBordEnseignantViewModel.cs` (23 lignes) : classe scellée sans propriété — tout est
  actuellement figé en littéraux XAML dans `TableauDeBordEnseignantView.axaml` (354 lignes),
  transcription fidèle du prototype `PLAN/prototype/tableau-de-bord-enseignant.html:92-207`. **La
  maquette visuelle est donc déjà entièrement construite** — l'en-tête, 4 `StatCard` (Mes classes,
  Élèves suivis, Cours aujourd'hui, Absences à traiter), un panneau « Mon emploi du temps » (2
  lignes figées), un panneau « Mes classes » (2 cartes figées), un panneau « Attention requise » (2
  items figés) et 3 liens « Accès rapides ». Rien à redessiner : câbler l'existant sur de vraies
  données suffit, comme pour le bloc `sync-status` de la Phase 3.
- **Blocage majeur découvert** : le système ne peut aujourd'hui absolument pas savoir, à la
  connexion, qu'un utilisateur EST un enseignant donné. Aucun rôle « Enseignant » n'est semé en base
  (seul `"ADMINISTRATEUR"` existe, `RoleConfiguration.cs`), aucune FK entre `Utilisateur` et
  `Enseignant` n'existe dans le domaine, rien n'est propagé dans le JWT (`JwtTokenGenerator.cs`) ni
  dans `SessionUtilisateur`. La case « Enseignant » du formulaire de création d'utilisateur
  (`UtilisateursNouveauViewModel.cs`) est un habillage visuel, explicitement documenté comme
  « jamais soumis à un backend réel ». Construire une vraie connexion enseignant en self-service
  demanderait du travail Domain/Application/Infrastructure (rôle semé, lien Utilisateur↔Enseignant,
  claims JWT) — le territoire de Sidikou (« le moteur »), pas celui de l'utilisateur seul.
- **Décision de portée actée avec l'utilisateur** : ce lot se limite à câbler le tableau de bord sur
  des données réelles, atteint **côté admin** depuis la Fiche enseignant (« voir son tableau de
  bord ») — même patron `Contexte*` déjà éprouvé 5 fois cette session pour les navigations
  Liste→Fiche. La vraie connexion enseignant en self-service est un chantier séparé, explicitement
  hors périmètre, à documenter comme prochaine étape à discuter avec Sidikou.
- **Disponibilité des données vérifiée service par service** :
  - `Evaluation` est déjà 100 % hors-ligne : `LocalEvaluationRepository`
    (`Client.Data`) + `ServiceEvaluationsLocal` (`Client/Services`) existent et fonctionnent, `Evaluation`
    est dans `EntitesSynchronisables`.
  - `AffectationEnseignant` est dans `EntitesSynchronisables` (synchronisé côté moteur) mais n'a
    **pas encore** de repository local côté client — seul `ServiceAffectationsEnseignants` (HTTP,
    `IAffectationEnseignantRepository`) existe aujourd'hui. Même situation que Documents en Phase 1 :
    HTTP maintenant, repository local un futur lot séparé (le commentaire XML de
    `IAffectationEnseignantRepository.cs` anticipe déjà explicitely ce câblage futur).
  - `CreneauEdt` reste bloqué pour un usage hors-ligne (pas de `LocalCreneauEdtRepository`, constat
    déjà posé en §13.1/§14.1) mais `ServiceCreneauxEdt` (HTTP, `ICreneauEdtRepository`) fonctionne
    déjà et sert déjà l'écran Emploi du temps existant.
  - Aucun champ ne relie directement `Presence` à `Enseignant` (vérifié : zéro occurrence
    d'`EnseignantId` dans `GenieSoft.Application/Presences/`) — attribuer des absences en attente à
    un enseignant demanderait une jointure Presence→Classe→Affectation côté Application, donc une
    nouvelle requête serveur. **Décision actée avec l'utilisateur** : traiter la carte « Absences à
    traiter » comme Stages/EDT — bloquée, documentée, pas câblée dans ce lot.
- **Mécanisme de navigation « Semaine complète » déjà entièrement disponible**, rien à construire :
  `ContexteEmploiDuTempsEnseignant` (`Services/ContexteEmploiDuTempsEnseignant.cs`,
  `(Guid EnseignantId, string EnseignantNom)? Prochain`) + la clé de navigation
  `"enseignants-emploi-du-temps"` (`MainViewModel.cs:292`) sont déjà utilisés par
  `EnseignantsListeViewModel`/`EnseignantsFicheViewModel` pour ouvrir l'écran EmploiDuTemps unifié
  pré-filtré sur un enseignant (`EmploiDuTempsViewModel` bascule automatiquement `ModeClasse = false`
  et présélectionne l'enseignant quand ce contexte est posé).

## Architecture

### 1. Navigation : entrée, retour, et sortie vers l'Emploi du temps

Nouvelle classe statique, `src/GenieSoft.Client/GenieSoft.Client/Services/ContexteTableauDeBordEnseignant.cs`
— même forme que `ContexteEmploiDuTempsEnseignant` (tuple, pas un objet dédié, puisqu'on n'a besoin
que de l'identité affichée, comme les autres `Contexte*`) :

```csharp
public static class ContexteTableauDeBordEnseignant
{
    public static (Guid EnseignantId, string EnseignantNom)? Prochain { get; set; }
}
```

- **Entrée** : `EnseignantsFicheViewModel` gagne une commande `VoirTableauDeBord` — pose
  `ContexteTableauDeBordEnseignant.Prochain = (_enseignant.Id, _enseignant.Nom)` (même variables déjà
  utilisées par la commande existante qui pose `ContexteEmploiDuTempsEnseignant.Prochain`, ligne 244)
  puis déclenche `NavigationDemandee` vers une nouvelle clé `"enseignants-tableau-de-bord"`.
  `MainViewModel.Ecrans`/`_ecranParCleNav` gagnent l'entrée correspondante (même patron que
  `"utilisateurs-fiche"`, Phase 2).
- **Retour** (« Ma fiche enseignant ») : `TableauDeBordEnseignantViewModel` pose
  `ContexteFicheEnseignant.Prochain` (déjà existant, déjà consommé par `EnseignantsFicheViewModel`)
  puis navigue vers la clé existante de la Fiche enseignant.
- **Sortie « Semaine complète »** : `TableauDeBordEnseignantViewModel` pose
  `ContexteEmploiDuTempsEnseignant.Prochain = (EnseignantId, EnseignantNom)` puis navigue vers
  `"enseignants-emploi-du-temps"` — troisième appelant d'un mécanisme déjà utilisé 2 fois ailleurs,
  aucune modification d'`EmploiDuTempsViewModel` nécessaire.
- **Repli sans contexte** : si `ContexteTableauDeBordEnseignant.Prochain` est `null` (écran atteint
  via le sélecteur de démonstration, sans passer par la Fiche), même convention que
  `UtilisateursFicheViewModel` — un enseignant de démonstration fixe (à choisir parmi les données de
  seed existantes à l'écriture du plan), pas une exception.

### 2. `TableauDeBordEnseignantViewModel` : des littéraux aux données réelles

Le ViewModel passe de 0 propriété à un chargement asynchrone au constructeur (même patron que les
autres écrans Fiche/Liste de ce projet — pas de conteneur DI, chaque service est instancié
directement) :

- **En-tête** (« Bonjour, {nom} », établissement, année scolaire) : le nom vient du contexte de
  navigation ci-dessus. L'établissement/année suivent le mécanisme déjà utilisé par les écrans
  existants (à confirmer précisément à l'écriture du plan — la session courante et
  `ServiceAnneesScolairesLocal` sont les candidats déjà vus en Phase 1).
- **Carte « Mes classes »** + panneau « Mes classes » : `ServiceAffectationsEnseignants` (HTTP),
  affectations filtrées sur cet enseignant — nombre de classes, noms, badge « Professeure/Professeur
  principal(e) » quand applicable.
- **Carte « Élèves suivis »** : dérivée des classes ci-dessus (effectif total, à travers les
  services classes/élèves déjà utilisés ailleurs dans le client).
- **Carte « Cours aujourd'hui »** + panneau « Mon emploi du temps » : `ServiceCreneauxEdt` (HTTP),
  créneaux filtrés sur cet enseignant et la date du jour.
- **Panneau « Attention requise » — item notes** : `ServiceEvaluationsLocal` (hors-ligne),
  évaluations filtrées sur cet enseignant — signal réel sur les évaluations en attente de saisie
  complète, remplace le texte figé « Saisie des notes du Trimestre 1 en cours ».
- **Carte « Absences à traiter » + item « absences à justifier »** : **volontairement non câblés**
  dans ce lot (voir Contexte) — restent visibles mais documentés comme en attente d'une requête
  serveur qui n'existe pas encore côté Application.

`TableauDeBordEnseignantView.axaml` : les littéraux figés deviennent des bindings vers les nouvelles
propriétés — transcription mécanique, même nature de travail que la Task 5 de la Phase 3
(`AppShell.axaml`), pas de nouveau composant visuel.

### 3. Liens de la maquette : câblés vs inertes (décision actée avec l'utilisateur)

- **Câblés** : « Ma fiche enseignant » (retour, §1), « Semaine complète » (EmploiDuTemps filtré,
  §1).
- **Volontairement inertes dans ce lot** : les 2 boutons « Accès rapides » restants (« Saisir mes
  notes », « Registre de présences ») — ils pointeraient vers les écrans Notes/Présences généraux,
  non filtrés sur cet enseignant ; aucune valeur ajoutée réelle sans ce filtrage, qui n'est pas dans
  ce lot.

## Tests

- TDD sur la logique de mise en forme du ViewModel : filtrage par enseignant de chaque source de
  données, calcul des compteurs (classes, élèves, cours du jour, évaluations en attente) — mêmes
  conventions que les tests existants de `DocumentsViewModel`/`UtilisateursFicheViewModel`.
- **Pas de test dédié sur la simple projection XAML** (littéraux → bindings) — même convention que
  `ProjeterGroupes`/`AppShell` (Phase 3) : transcription déterministe, pas de logique métier propre.
- Vérification manuelle par lancement de l'application documentée honnêtement selon ce qui est
  réellement observable dans l'environnement d'exécution (même convention que RAPPORT.md §11.5/§14.5
  si l'environnement reste headless).

## Hors périmètre (explicite)

- **Vraie connexion enseignant en self-service** (rôle semé, lien Utilisateur↔Enseignant, claims
  JWT, routage par rôle dans `MainViewModel.SurConnexionReussie`) — chantier séparé, croise le
  territoire de Sidikou, à documenter dans RAPPORT.md comme prochaine étape à discuter avec lui, pas
  attaqué ici.
- **Carte/item « Absences à traiter »** — bloqué en amont par l'absence d'une requête serveur
  joignant Presence→Classe→Affectation→Enseignant (voir Contexte).
- **Repository local pour `AffectationEnseignant`/`CreneauEdt`** — ce lot reste HTTP pour ces deux
  sources, comme Documents en Phase 1 ; un futur lot séparé pourra les faire rejoindre le patron
  `Service*Local` quand Sidikou aura livré les repositories locaux correspondants.
- **Boutons « Saisir mes notes »/« Registre de présences »** — restent inertes (voir §3).
- **Écran « États » (`EtatsViewModel`/`EtatsView`)** — sans rapport avec ce chantier, catalogue de
  référence QA interne, non concerné par cette conception.

## État

**Statut** : conception validée, rien implémenté à l'écriture de cette spec — le plan
d'implémentation suit (`writing-plans`).
