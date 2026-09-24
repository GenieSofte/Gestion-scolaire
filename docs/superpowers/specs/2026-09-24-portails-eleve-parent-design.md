# Portails Élève/Parent — câblage sur données réelles

**Statut** : conception validée en dialogue avec l'utilisateur (2026-09-24).

## Contexte

`PortailEleveViewModel`/`PortailParentViewModel` sont aujourd'hui 100 % démonstratifs — aucune
propriété liée à une session ou une navigation réelle. Les deux réutilisent déjà les types
`NoteLigne`/`VersementLigne` (`ViewModels/Eleves`), les mêmes que `ElevesFicheViewModel` (lui-même
encore démonstratif sur ces deux points). `PortailEleveView`/`PortailParentView` ne sont atteints
aujourd'hui que via le sélecteur de démonstration (`MainViewModel.Ecrans`) — aucune navigation réelle
n'existe vers eux.

**Vérifié dans le code avant conception** :
- Aucun rôle « Élève »/« Parent » n'est semé en base, aucune FK `Utilisateur`↔`Eleve`/`Tuteur`
  n'existe, rien n'est propagé dans le JWT — exactement le même blocage déjà documenté pour la vraie
  connexion enseignant en self-service (spec Tableau de bord Enseignant, 2026-09-23). **Décision actée
  avec l'utilisateur** : ce lot se limite à un accès **côté admin**, atteint depuis la Fiche Élève
  (« Voir le portail élève »/« Voir le portail parent »), même patron `Contexte*` déjà éprouvé 8 fois.
  Le self-service élève/parent reste un chantier séparé, à discuter avec Sidikou.
- **Repositories réels déjà disponibles**, tous du patron liste-complète-filtrée-côté-appelant déjà
  utilisé au Tableau de bord Enseignant : `INoteRepository.ObtenirNotesAsync` (`NoteApiDto(Id,
  EvaluationId, EleveId, Valeur, Absent)` — **aucun champ appréciation**, décision actée : la colonne
  est retirée du gabarit, pas de texte inventé) ; `IEvaluationRepository`/`IMatiereRepository` pour
  résoudre matière/coefficient d'une note via son `EvaluationId` ; `IPresenceRepository`
  (`PresenceApiDto(Id, EleveId, ClasseId, Date, Statut, MotifAbsenceId, JustificationStatut,
  EnregistrePar)`) ; `IEcheancierRepository`/`IPaiementRepository`
  (`EcheancierApiDto(Id, EleveId, TypeFraisId, PeriodeFraisId, MontantTotal, Echeance, MontantPaye,
  Solde, Statut)` / `PaiementApiDto(Id, EleveId, EcheancierId, Montant, DatePaiement, ModePaiementId,
  ...)`) ; `IInscriptionRepository`/`IClasseRepository` pour résoudre la classe courante de l'élève
  (`EleveLigne` ne porte pas `ClasseId`, comme `ElevesFicheViewModel` le fait déjà) ;
  `IEleveTuteurRepository`/`ITuteurRepository` pour résoudre le(s) tuteur(s) liés (Portail Parent).
- **`ContexteFicheEleve`/`EleveLigne` déjà éprouvés** : `EleveLigne` (classe, pas un tuple) porte
  Id/Prenom/NomFamille/Nom/Matricule/Actif/DateNaissance/Sexe. **Leçon retenue de la revue finale du
  Tableau de bord Enseignant (défaut C2)** : le nouveau contexte de ce lot transmettra **l'objet
  `EleveLigne` d'origine**, jamais un tuple Id/Nom reconstruit — tout retour vers la Fiche Élève doit
  renvoyer l'objet exact, sans reconstruction dégradée.

## Architecture

### 1. Navigation : entrée depuis la Fiche Élève, retour vers la Fiche Élève

Nouvelle classe statique, `src/GenieSoft.Client/GenieSoft.Client/Services/ContextePortailEleve.cs` :

```csharp
public static class ContextePortailEleve
{
    public static EleveLigne? Prochain { get; set; }
}
```

- **Entrée** : `ElevesFicheViewModel` gagne deux commandes, `VoirPortailEleve`/`VoirPortailParent` —
  posent `ContextePortailEleve.Prochain = _eleve` (champ déjà existant) puis naviguent vers
  `"eleves-portail-eleve"`/`"eleves-portail-parent"` (nouvelles clés, `MainViewModel._ecranParCleNav`).
  Emplacement dans la vue : menu « Plus d'actions » de `ElevesFicheView.axaml`, même patron que le
  dropdown-item ajouté pour le Tableau de bord Enseignant.
- **Retour** (« Retour à la fiche ») : `PortailEleveViewModel`/`PortailParentViewModel` posent
  `ContexteFicheEleve.Prochain = _eleve` (l'objet reçu, jamais reconstruit) puis naviguent vers
  `"eleves-fiche"`.
- **Repli sans contexte** : élève de démonstration **« Aminata Souleymane »** (déjà le repli établi
  ailleurs dans ce client pour cette même figure) — un `EleveLigne` minimal construit en dur dans le
  ViewModel, pas de tuple.

### 2. `PortailEleveViewModel`/`PortailParentViewModel` : des littéraux aux données réelles

Chargement asynchrone au constructeur (patron `Task.WhenAll` déjà éprouvé), gating sur
`SessionUtilisateur.EstConnecte` :

- **Identité** : `Nom`/`Initiales` viennent de `_eleve` (contexte). **Classe courante** : résolue via
  `IInscriptionRepository` filtré sur `EleveId` (inscription la plus récente par `AnneeScolaireId`,
  même logique que `ElevesFicheViewModel`), puis `IClasseRepository` pour le nom de classe.
- **Notes** (les deux portails) : `INoteRepository` filtré sur `EleveId`, jointes à
  `IEvaluationRepository` (nom de matière via `IMatiereRepository`, coefficient via l'évaluation) —
  projetées en `NoteLigne(Matiere, Coefficient, Note, Appreciation: "")` — **le paramètre
  `Appreciation` du record existant reste mais n'est plus lu par le gabarit XAML** (colonne retirée de
  la vue, pas de nouveau type dupliqué).
- **Versements** (Portail Parent seulement, comme aujourd'hui) : `IEcheancierRepository` +
  `IPaiementRepository` filtrés sur `EleveId`, un `VersementLigne` par échéancier (réglé si `Solde ==
  0`, à venir sinon, `Echeance` affichée si future) — même forme que `VersementLigne` existant.
- **Alerte présences** (bonus réel, les deux portails, remplace le texte figé du panneau
  « alertes ») : compteur `IPresenceRepository` filtré sur `EleveId` et
  `JustificationStatut == EnAttente` — « N absence(s) en attente de justification ».
- **Portail Parent seulement — identité du tuteur** : `IEleveTuteurRepository` filtré sur `EleveId`
  puis `ITuteurRepository` — **premier tuteur lié affiché** (décision de portée : un élève avec
  plusieurs tuteurs n'affiche que le premier en V1, documenté comme limite connue, même esprit que les
  autres « collapse honnête » de ce projet).
- **Explicitement laissés littéraux/inertes** (décision de portée, hors périmètre de ce lot) :
  eyebrow établissement/année ; stat-grid détaillé au-delà du strict nécessaire pour l'identité et
  l'alerte présences ; emploi du temps du jour ; boutons « Accès rapides »/« Bulletin imprimable » (pas
  de capacité PDF dans ce client) ; déconnexion/bascule de thème.

### 3. Vues : des littéraux aux bindings

`PortailEleveView.axaml`/`PortailParentView.axaml` : transcription mécanique des littéraux vers des
bindings (même nature de travail que la Task 5 du Tableau de bord Enseignant) — pas de nouveau
composant visuel. Colonne « Appréciation » du tableau Notes retirée (2 colonnes → Matière/Coefficient
restent, Note reste, Appréciation disparaît — décision actée ci-dessus).

## Tests

- TDD sur toute logique de résolution/filtrage/agrégation (classe courante par élève, notes jointes à
  l'évaluation/matière, versements dérivés échéancier+paiement, compteur d'alerte présences,
  résolution du premier tuteur) — même convention que le reste du projet.
- Pas de test dédié sur la simple transcription XAML (littéraux → bindings).
- Vérification manuelle par lancement de l'application documentée honnêtement selon ce qui est
  réellement observable dans l'environnement d'exécution (même convention que RAPPORT.md §16.5).

## Hors périmètre (explicite)

- Vraie connexion élève/parent en self-service (rôle, FK, JWT, routage) — chantier séparé, territoire
  de Sidikou.
- Emploi du temps du jour, eyebrow établissement/année, boutons imprimer/télécharger, déconnexion,
  bascule de thème — restent littéraux/inertes.
- Élève avec plusieurs tuteurs (Portail Parent) — seul le premier tuteur lié est affiché en V1.
- Seuls `ITuteurRepository`/`IEleveTuteurRepository` (résolution du tuteur, Portail Parent) restent
  HTTP — vérifié dans le code avant cette spec, aucun `ServiceTuteursLocal`/`ServiceElevesTuteursLocal`
  n'existe. Toutes les autres sources de ce lot (Notes, Évaluations, Matières, Inscriptions, Classes,
  Présences, Échéanciers, Paiements) ont déjà leur version hors-ligne livrée par Sidikou —
  `ServiceNotesLocal`, `ServiceEvaluationsLocal`, `ServiceMatieresLocal`, `ServiceInscriptionsLocal`,
  `ServiceClassesLocal`, `ServicePresencesLocal`, `ServiceEcheanciersLocal`, `ServicePaiementsLocal`
  existent tous. Le constructeur parameterless de convenance compose donc ces versions `*Local` pour
  tout sauf Tuteur/EleveTuteur — cohérent avec le principe hors-ligne-first du projet, à l'inverse du
  Tableau de bord Enseignant où les sources HTTP étaient les seules disponibles.

## État

**Statut** : conception validée, rien implémenté à l'écriture de cette spec — le plan d'implémentation
suit (`writing-plans`).
