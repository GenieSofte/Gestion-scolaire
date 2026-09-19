# Généralisation du registre de synchronisation — mécanisme partagé + lot 1 (structure scolaire) — conception

**Statut** : conception validée en dialogue avec l'utilisateur (2026-09-16), en
attente de relecture avant passage à `writing-plans`.

## Contexte

C'est le deuxième des trois sous-projets qui composent l'étape 6 de la
feuille de route de synchronisation offline-first (voir
`docs/superpowers/plans/2026-09-14-etat-projet-et-prochaines-etapes.md`,
sections 3 et 6bis/6ter), le premier (journaliser les écritures serveur)
étant terminé et fusionné. Les deux autres — brancher les 37 ViewModels sur
des repositories locaux — restent hors périmètre, traités séparément.

Le registre de synchronisation (`EntitesSynchronisables`,
`IRegistreEntitesSynchronisables`, `FusionChampsHelper`,
`JournalisationServeurInterceptor`) couvre aujourd'hui 6 entités (`Eleve` +
les 5 entités d'authentification de l'étape 5). Il reste environ 51 autres
entités dans le modèle de domaine. Vu le volume, ce sous-projet est
lui-même découpé en lots par domaine fonctionnel, chacun avec son propre
cycle spec → plan → implémentation :

1. **Structure scolaire / référentiels** (ce document) : `AnneeScolaire`,
   `TypeFiliere`, `Filiere`, `StatutEnseignant`, `Enseignant`, `Matiere`,
   `NiveauClasse`, `Classe`, `AffectationEnseignant`,
   `EtablissementCycleActif`, `StatutEleve` — 11 entités.
2. Élèves & vie scolaire (`Inscription`, `Tuteur`, `EleveTuteur`,
   `DocumentEleve`, `HistoriqueScolaire`, `HistoriqueStatutEleve`,
   `MotifAbsence`, `Presence`, `AutorisationSortie`, `AlerteAbsence`,
   `TypeIncident`, `IncidentDisciplinaire`, `TypeSanction`, `Sanction`,
   `TypeDocument`).
3. Notes & évaluations (`PeriodeNotation`, `CoefficientMatiere`,
   `BaremeNotation`, `TypeEvaluation`, `Evaluation`, `Note`,
   `JournalAuditNotes`, `SynthesePeriodeEleve`).
4. Finances (`TypeFrais`, `PeriodeFrais`, `ModePaiement`, `Echeancier`,
   `Recu`, `Paiement`, `SyntheseFinanciereEleve`).
5. Bulletins (`GabaritBulletin`, `Bulletin`, `LigneBulletin`,
   `SyntheseBulletin`).
6. Emploi du temps / divers (`CreneauEdt`, `DocumentGenere`, `JournalAudit`,
   `JournalSynchronisation`, `JournalConflit`, `Appareil`).

**`Pays` et `Etablissement` restent définitivement hors du registre** :
`Pays` est une référence purement globale (comme `Permission`), et
`Etablissement` est l'établissement lui-même, pas une donnée à synchroniser
vers lui.

Ce document couvre le **mécanisme partagé** (nécessaire une seule fois,
utilisé par les 5 lots suivants) et le **lot 1** en détail.

## Découverte faite pendant le brainstorming : deux familles d'entités, pas une

En classant les ~51 entités restantes par leur classe de base, une
distinction structurelle est apparue, absente de la conception initiale de
l'étape 5 :

1. **Sous-types d'`EntiteEtablissement`** (la majorité) — établissement
   obligatoire, non-nullable. Traitement identique à `Eleve`/`Utilisateur`
   de l'étape 5.
2. **Entités "hybrides système/établissement"** — héritent d'`EntiteBase`
   directement (pas `EntiteEtablissement`), avec un flag `Systeme` et un
   `EtablissementId` **nullable** : une ligne système (`Systeme=true`,
   `EtablissementId=null`) est partagée par tous les établissements (comme
   `Permission`/`Role` de l'étape 5, déjà semée identiquement partout via
   `HasData`), mais un établissement peut aussi créer sa propre ligne
   personnalisée (`Systeme=false`, `EtablissementId` renseigné) — et
   celle-ci, elle, doit être synchronisée vers les postes de CET
   établissement. Dans ce lot : `TypeFiliere`, `StatutEnseignant`,
   `StatutEleve`. Le même schéma revient dans presque tous les lots
   suivants (`TypeIncident`, `TypeSanction`, `TypeDocument`,
   `BaremeNotation`, `TypeEvaluation`, `TypeFrais`, `PeriodeFrais`,
   `ModePaiement`, `GabaritBulletin` — une douzaine au total sur l'ensemble
   des 5 lots restants), d'où la décision de résoudre ce mécanisme une
   seule fois ici plutôt que de le réinventer à chaque lot.

Le mécanisme actuel (`JournalisationServeurInterceptor`, les vérifications
de cloisonnement de `PousserChangementsHandler`) ne détecte QUE les
sous-types d'`EntiteEtablissement` — les entités hybrides lui sont
invisibles aujourd'hui, et le resteraient sans le changement décrit
ci-dessous.

## Décision validée : détection par interface marqueur

**`IEntiteHybrideEtablissement`**, une interface Domain simple :

```csharp
namespace GenieSoft.Domain.Common;

public interface IEntiteHybrideEtablissement
{
    Guid? EtablissementId { get; }
}
```

Chaque entité hybride l'implémente explicitement (`TypeFiliere`,
`StatutEnseignant`, `StatutEleve` dans ce lot) — elles ont déjà cette
propriété publique (`Guid? EtablissementId { get; private set; }`), donc
c'est un simple ajout `: IEntiteHybrideEtablissement` sur la déclaration de
classe, aucun nouveau membre à écrire. Alternative écartée : détecter par
réflexion une propriété nommée "EtablissementId" sans interface dédiée —
plus rapide à écrire mais fragile (un futur champ nommé pareil sans lien
avec ce concept casserait silencieusement l'hypothèse). L'interface
explicite est vérifiable à la compilation.

**Point d'accès unique** pour lire l'établissement d'une entité, quelle que
soit sa famille :

```csharp
namespace GenieSoft.Domain.Common;

public static class EntiteEtablissementHelper
{
    public static Guid? ObtenirEtablissementId(EntiteBase entite) => entite switch
    {
        EntiteEtablissement e => e.EtablissementId,
        IEntiteHybrideEtablissement h => h.EtablissementId,
        _ => null,
    };
}
```

Une ligne système hybride (`Systeme=true`, `EtablissementId=null`) résout
donc vers `null` — exactement comme `Permission` aujourd'hui : jamais
journalisée, jamais cloisonnée par établissement. Un `Permission`/`Role`/
`RolePermission` (étape 5) reste `null` aussi puisqu'ils n'implémentent pas
cette interface — **ce sous-projet ne les rétrofit pas** (leur cloisonnement
multi-tenant partiel, déjà signalé comme point ouvert par la revue finale
de l'étape 5, reste un sujet séparé pour une future décision, hors
périmètre ici).

## Les deux points d'usage à généraliser

**`JournalisationServeurInterceptor`** (`GenieSoft.Infrastructure`) : scanne
aujourd'hui `ChangeTracker.Entries<EntiteEtablissement>()`. Passe à scanner
`Entries<EntiteBase>()` et résout l'établissement via
`EntiteEtablissementHelper.ObtenirEtablissementId(...)`, ignorant toute
entité qui résout vers `null` (ligne système, ou entité hors registre) —
le filtre `EntitesSynchronisables.ObtenirType(nomTable) is null` reste
inchangé et continue de s'appliquer en premier.

**`PousserChangementsHandler`** (`GenieSoft.Application`) : deux points
précis à toucher, aucun autre —
1. La vérification de cloisonnement sur la branche Modification
   (`entite is EntiteEtablissement entiteEtablissement && ...`) passe par
   le même helper : si l'établissement résolu est non-null et différent de
   `request.EtablissementId`, rejet (comme aujourd'hui) ; si résolu à
   `null` (ligne système), aucune vérification, comportement inchangé.
2. `ForcerEtablissement` (branche Création) étend sa condition
   d'applicabilité de "est un `EntiteEtablissement`" à "est un
   `EntiteEtablissement` OU implémente `IEntiteHybrideEtablissement`" — une
   création poussée par un client représente toujours une ligne
   personnalisée de CET établissement (les lignes système ne sont jamais
   créées via l'application, seulement semées par migration), donc
   l'établissement de la requête est imposé de la même façon pour les deux
   familles.

`EcarterEtablissementUsurpe` (branche Modification) **ne change pas** :
elle agit déjà par nom de champ (`"EtablissementId"`) sans condition de
type, donc elle couvre les entités hybrides sans modification.
`TirerChangementsHandler`, `MoteurSynchronisation` et
`RegistreEntitesSynchronisablesEf` ne font aucune distinction de famille
aujourd'hui (routage uniquement par `EntitesSynchronisables`) — **aucun
changement nécessaire** dans ces trois fichiers.

## Traitement mécanique par entité (identique à l'étape 5)

Pour chacune des 11 entités du lot 1 :
1. Ajouter le type à `EntitesSynchronisables` (clé = `Type.Name.ToLowerInvariant()`,
   comme pour les 6 entités déjà couvertes).
2. Déplacer sa configuration EF de `GenieSoft.Infrastructure/Persistence/Configurations/`
   vers `GenieSoft.Persistence.Commun/Configurations/` (changement de
   namespace uniquement) et y ajouter l'appel
   `builder.ConfigurerColonnesSynchronisation()`.
3. Pour `TypeFiliere`, `StatutEnseignant`, `StatutEleve` : ajouter
   `: IEntiteHybrideEtablissement` à la déclaration de classe (aucun autre
   changement, la propriété existe déjà).
4. Ajouter le `DbSet` correspondant à `GenieSoftLocalDbContext` et appliquer
   sa configuration dans `OnModelCreating`.

**Aucune des 11 configurations de ce lot n'a de `HasData`** (vérifié) — pas
de piège de seed à corriger cette fois, contrairement à l'étape 5.

`GenieSoftDbContext.OnModelCreating`'s boucle d'ignore n'a besoin d'AUCUNE
modification : elle dérive déjà son exclusion de `EntitesSynchronisables`
depuis l'étape 5 (`EntitesSynchronisables.ObtenirType(entityType.ClrType.Name.ToLowerInvariant()) == entityType.ClrType`)
— ajouter une entrée au registre suffit à la faire sortir automatiquement
de la liste d'exclusion.

Une seule migration serveur pour les 11 entités du lot (4 colonnes ×
11 tables = 44 `AddColumn`).

## Tests

1. **Domain** : test unitaire de `EntiteEtablissementHelper.ObtenirEtablissementId`
   couvrant les 3 cas (`EntiteEtablissement`, `IEntiteHybrideEtablissement`
   avec établissement, entité hors des deux familles → `null`).
2. **Infrastructure** : étendre `JournalisationServeurInterceptorTests.cs`
   avec un cas hybride — une entité `IEntiteHybrideEtablissement`
   personnalisée (`Systeme=false`) est journalisée, une ligne système
   (`Systeme=true`) ne l'est pas.
3. **Application** : étendre `PousserChangementsHandlerTests.cs` avec le
   cas hybride équivalent pour `ForcerEtablissement`/le rejet de
   modification cross-établissement.
4. **Bout-en-bout** : un fait dans `SynchronisationBoutEnBoutTests.cs`
   prouvant qu'une entité hybride personnalisée (ex. un `StatutEleve` créé
   par un établissement) se synchronise entre deux appareils comme
   `Eleve`/`Utilisateur`, tandis qu'une ligne système ne se propage pas via
   ce mécanisme (déjà semée identiquement des deux côtés).

## Contraintes globales

1. Nommage français partout, cohérent avec l'existant.
2. TDD strict sur le mécanisme partagé ; TDD standard sur le traitement
   mécanique par entité.
3. Aucune régression sur les suites existantes, en particulier les 3 faits
   bout-en-bout déjà en place (`Eleve`, `Utilisateur`, l'utilisateur amorcé
   côté serveur).
4. Les repositories forts typés existants ne sont jamais remplacés par le
   registre générique.

## Hors périmètre (explicitement différé)

- Les 5 autres lots (Élèves & vie scolaire, Notes & évaluations, Finances,
  Bulletins, Emploi du temps/divers) — chacun son propre cycle spec → plan,
  réutilisant le mécanisme partagé posé ici sans nouvelle conception.
- Le rétrofit de `Role`/`Permission`/`RolePermission` (étape 5) avec
  `IEntiteHybrideEtablissement` — point ouvert séparé, déjà signalé par la
  revue finale de l'étape 5.
- Le sous-projet 3 de l'étape 6 (branchement des 37 ViewModels).
- `Pays` et `Etablissement`.

## Auto-relecture

- **Lacunes** : la seule zone d'ambiguïté possible (comment détecter les
  entités hybrides) a été explicitement tranchée par l'utilisateur
  (interface marqueur plutôt que réflexion par nom de propriété).
- **Cohérence interne** : le point d'accès unique (`EntiteEtablissementHelper`)
  est utilisé de façon identique dans les deux points de généralisation
  (`JournalisationServeurInterceptor`, `PousserChangementsHandler`) — pas
  de logique dupliquée ou divergente entre les deux.
- **Portée** : ce document couvre le mécanisme partagé (réutilisé par les 5
  lots suivants sans nouvelle conception) et le détail complet du lot 1
  uniquement — les lots 2 à 6 sont volontairement laissés à leur propre
  cycle spec → plan, une fois le mécanisme validé en production sur le
  lot 1.
- **Ambiguïté** : le traitement de `ForcerEtablissement` pour une création
  hybride qui prétendrait être une ligne système (`Systeme=true` poussé
  avec un établissement forcé) pourrait sembler sous-spécifié — clarifié
  explicitement : ce sous-projet ne rajoute aucune validation au-delà de ce
  qui existe déjà (le chemin générique par réflexion contourne déjà toutes
  les invariantes de domaine depuis l'étape 5, un risque déjà accepté, pas
  nouveau ici).
