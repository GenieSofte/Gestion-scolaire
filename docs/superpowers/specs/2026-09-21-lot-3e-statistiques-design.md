# Lot 3e du sous-projet 3 : reconstruire l'écran Statistiques sur le local — conception

**Statut** : conception validée en dialogue avec l'utilisateur (2026-09-21).

## Contexte

Sous-projet 3 (branchement des ViewModels sur des repositories locaux), après les lots 3a (Fondation + Élèves), 3b (7 domaines HTTP restants), 3c (reconstruction de l'écran Notes) et 3d (reconstruction de l'écran Finances), tous terminés et fusionnés.

**Groupes candidats passés en revue avant de choisir celui-ci** (recherche dédiée, voir la session) :
- **Documents** (écran liste) — candidat valable, une entité serveur `DocumentGenere` existe déjà et est déjà synchronisée, mais nécessite un nouveau repository/service client. Pas retenu pour ce lot, reste candidat pour un lot futur.
- **Parametres** — gain partiel seulement (2 de ses 5 onglets réutilisent des repositories déjà posés au lot Notes), le reste hors périmètre faute de support serveur. Pas retenu.
- **JournalAudit** — **initialement soupçonné réutilisable** (le sous-projet 1 a journalisé les écritures serveur), **mais vérifié et écarté** : la table `JournalAudit` existe mais n'est jamais écrite nulle part dans le code, aucune méthode de lecture n'existe côté domaine, et ce que le sous-projet 1 a réellement construit (`ChangementServeur`, via `JournalisationServeurInterceptor`) est un journal de synchro technique (table/id/opération), pas un journal lisible par un humain. Câbler cet écran nécessiterait d'abord d'écrire dans `JournalAudit` depuis de nombreux handlers Application — un chantier serveur réel, hors périmètre d'un lot de câblage client.
- **Examens** — écarté, aucun concept n'existe côté serveur (ni entité, ni repository, ni commande) — le plus gros chantier du groupe, backend complet à construire avant tout câblage client.
- **Auth restant** (MotDePasseOublie/PremiereConnexion) — pas de défaut architectural, mais nécessite l'ajout d'une vraie capacité de réinitialisation de mot de passe à `ServiceAuthLocale`/`IServiceAuthentification`, qui n'existe pas aujourd'hui (seule `SeConnecterAsync` existe). Candidat pour un lot futur.
- **Statistiques** — retenu : aucun nouveau repository nécessaire, réutilise entièrement ce qui est déjà local.

**Vérifié directement dans le code avant conception** : `StatistiquesViewModel.cs` n'a qu'un constructeur sans paramètre, toutes ses collections (`Points`, `PointsSecondaires`, `Segments`, `EffectifParAge`, `EffectifClasseCollege`, `EffectifClasseLycee`) sont des littéraux figés, et les 4 index de filtre (`AnneeIndex`/`CycleIndex`/`ClasseIndex`/`SexeIndex`) ne pilotent aucune requête — changer un filtre n'a aucun effet. Les 4 `StatCard` d'en-tête (`StatistiquesView.axaml`) sont également en dur.

**Point important, déjà résolu par le prototype lui-même, pas une découverte de ce lot** : la StatCard "Taux de réussite global" et les 2 courbes `MiniCourbe` (taux de réussite BEPC/BAC sur 3 ans) sont déjà explicitement documentées dans le code comme des données d'exemple — la vue porte déjà un commentaire ET un bandeau d'avertissement visible ("Données d'exemple — nécessite une table des résultats d'examens (non encore construite dans le schéma)"). Confirmé par la recherche : `Examens` n'a aucune fondation serveur. Ce lot ne change rien à cette partie de l'écran.

**Ce qui manque côté client, à construire dans ce lot** : `EleveApiDto` (`Client.Services`) n'expose aujourd'hui ni `DateNaissance` ni `Sexe` — deux champs qui existent déjà sur l'entité domaine `Eleve` (vérifié : `Eleve(etablissementId, numeroMatricule, prenom, nom, dateNaissance, statutEleveId, sexe)`) mais que le DTO client ne transportait pas, n'en ayant pas eu besoin jusqu'ici. **`Sexe` est une chaîne libre nullable** (`string?`, ≤10 caractères) mais les seules valeurs jamais écrites par le client sont exactement `"Masculin"`, `"Féminin"`, ou `null` (jamais renseigné) — vérifié dans `ElevesNouveauViewModel.cs`.

## Architecture

### 1. Extension d'un DTO existant (pas de nouveau repository)

`EleveApiDto` (`src/GenieSoft.Client/GenieSoft.Client/Services/ServiceEleves.cs`) gagne deux champs :

```csharp
public sealed record EleveApiDto(
    Guid Id, string NumeroMatricule, string Prenom, string Nom, Guid StatutEleveId, bool Actif,
    DateTime DateNaissance, string? Sexe);
```

**Tous les points de construction de ce DTO doivent être mis à jour, pas seulement `ServiceElevesLocal`** — à vérifier exhaustivement à l'écriture du plan (recherche de tous les `new EleveApiDto(`), pas supposé. `ServiceElevesLocal.ObtenirElevesAsync` (déjà local) est le principal point de mapping à corriger ; `ServiceEleves.cs` (HTTP, non utilisé par aucun écran câblé aujourd'hui mais toujours présent dans le code) doit rester cohérent avec le contrat Api réel (à vérifier : le DTO serveur expose-t-il déjà ces deux champs ?).

**Réutilisé tel quel, aucun changement** : `IClasseRepository`/`ServiceClassesLocal`, `IInscriptionRepository`/`ServiceInscriptionsLocal`, `IAnneeScolaireRepository`/`ServiceAnneesScolairesLocal`.

### 2. Population filtrée commune

Les 4 filtres (Année scolaire / Cycle / Classe / Sexe) déterminent ensemble UN SEUL ensemble d'élèves filtrés, dont dérivent toutes les statistiques affichées — aucune carte n'a sa propre logique de filtrage isolée :

1. **Année scolaire** : ne garde que les élèves ayant une `Inscription` pour l'année sélectionnée. Menu peuplé via `ServiceAnneesScolairesLocal`, sélection par défaut sur l'année dont `DateDebut` est la plus récente (même heuristique "année courante" que le lot 3d, aucun signal `EnCours` n'existe sur `AnneeScolaireApiDto`).
2. **Cycle** : ne garde que les élèves dont la classe (résolue via leur `Inscription` pour l'année sélectionnée) a le `Cycle` demandé (Collège/Lycée), ou tous si "Tous les cycles".
3. **Classe** : restreint à une classe précise (menu peuplé et filtré par le Cycle+Année déjà sélectionnés), ou toutes les classes du cycle sélectionné.
4. **Sexe** : restreint à `Sexe == "Masculin"` ou `"Féminin"`, ou tous.

**Nombre de classes** (StatCard 2) = nombre de classes DISTINCTES parmi les élèves filtrés — pas un calcul indépendant des 3 autres filtres. Si le filtre Sexe élimine toute une classe (aucune fille dans une classe donnée, par exemple), cette classe ne compte plus — comportement assumé, pas de règle spéciale pour cette carte.

### 3. Formules de calcul (deux conventions différentes, vérifiées dans les données du prototype — à respecter exactement, pas à harmoniser)

- **Effectif par âge** (`EffectifParAge`, 5 tranches : 11-12, 13-14, 15-16, 17-18, 19+, âge calculé par rapport à la date du jour) : `Pourcentage` = part du TOTAL de la population filtrée. Vérifié : 210 élèves sur un total de 1284 donne 16,4 dans les données du prototype (210/1284×100 = 16,36 ≈ 16,4).
- **Effectif par classe** (`EffectifClasseCollege`/`EffectifClasseLycee`, une ligne par classe du cycle correspondant parmi les classes filtrées) : `Pourcentage` = part du MAXIMUM de la liste (la classe la plus peuplée vaut 100 %). Vérifié : 52 élèves (max) → 100, 49 élèves → 94,2 (49/52×100 = 94,23 ≈ 94,2).
- **Répartition par sexe** (StatCard 3 + `Segments` du donut) : calculée UNIQUEMENT sur les élèves de la population filtrée dont `Sexe` est renseigné (`"Masculin"` ou `"Féminin"`) — un élève sans sexe renseigné n'entre dans aucun des deux segments et ne fausse pas le pourcentage (décision déjà validée). L'effectif total (StatCard 1), lui, compte TOUS les élèves filtrés, sexe renseigné ou non.
- **Effectif total** (StatCard 1) = nombre d'élèves dans la population filtrée.

### 3 bis. Correction après la revue finale (le plan et cette spec se trompaient)

Deux points ci-dessus sont **remplacés** par les décisions suivantes, prises après que la revue finale a reproduit les défauts avec des sondes :
- **Cycle Primaire est dans le périmètre** (la spec et le plan l'excluaient) : filtre Cycle à 4 entrées (Tous/Primaire/Collège/Lycée), 3ᵉ groupe "Primaire" dans Effectif par classe masqué s'il est vide, et tranche d'âge "< 11 ans" pour que la carte d'âge se réconcilie avec l'effectif total.
- **La population filtrée compte des élèves distincts**, pas des inscriptions (un `Transfert` en cours d'année produit deux inscriptions pour un même élève). Effectif par classe, lui, compte les inscriptions par classe : un élève transféré figure dans les deux listes.
- **`Sexe` est classé de façon tolérante** (casse, accents, initiale f/m) car les données arrivent par synchronisation ; les élèves sans sexe reconnu restent dans l'effectif total, hors de la répartition, et leur nombre est affiché.

### 4. Hors périmètre explicite de ce lot

- **StatCard "Taux de réussite global"** et les **2 courbes `MiniCourbe`** (taux de réussite BEPC/BAC) — restent des données d'exemple inchangées, déjà documentées comme telles par le prototype lui-même (bandeau d'avertissement déjà visible dans la vue). Nécessitent le domaine Examens, qui n'existe pas.
- **Documents, Parametres, JournalAudit, Examens, Auth restant** — écartés de ce lot, voir "Contexte" ci-dessus pour le détail de chaque décision.
- **Écrans "Fiche", Portails, Emploi du temps** — toujours hors périmètre de tout le sous-projet 3.

### 5. Tests

**Aucun nouveau `Local*Repository`, donc aucun nouveau test de repository.** Première fois dans ce sous-projet où la logique métier principale d'un lot vit entièrement dans le ViewModel (agrégation, filtrage croisé, les deux conventions de pourcentage) plutôt que dans une couche repository — les tests unitaires vivent donc dans `GenieSoft.Client.Tests` (net10.0), pas `Client.Data.Tests` (net8.0), une première pour ce sous-projet. Couverture attendue : chaque formule de pourcentage (les deux conventions, séparément), le filtrage croisé Année/Cycle/Classe/Sexe (y compris la population vide), l'exclusion des élèves sans sexe renseigné du calcul de répartition, le calcul des tranches d'âge aux limites (un élève exactement à l'anniversaire d'une tranche). Vérification manuelle interactive de l'écran (bascule des 4 filtres) avant de considérer la tâche UI terminée, en plus des tests automatisés — même limite assumée et signalée qu'aux lots 3c/3d (agent sans outil GUI).

## Hors périmètre de ce sous-projet (rappel, hérité)

Voir `docs/superpowers/specs/2026-09-19-branchement-viewmodels-repositories-locaux-design.md` pour la liste complète des exclusions du sous-projet 3 dans son ensemble.
