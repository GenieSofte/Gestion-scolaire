# CONVENTIONS.md

> Document fixe. Partie A reprise du template ; partie B remplie le 2026-11-04 à partir des habitudes réelles du code.

## Partie A — Principes d'ingénierie (philosophie de conception)

Ces principes guident la façon de penser le code, au-delà des règles de syntaxe. Ils s'appliquent à chaque décision technique, indépendamment du langage ou du framework.

### 1. Lisibilité du code
Un programme est écrit pour être relu par des humains, pas seulement exécuté par une machine. Noms explicites, fonctions courtes à responsabilité unique, commentaires qui expliquent le *pourquoi* plutôt que le *comment*.
→ Application : interdiction des noms génériques (`data`, `temp`, `x`) sauf variables triviales de boucle.

### 2. Modularité
Découper le programme en modules indépendants, chacun avec une responsabilité précise, communiquant via des interfaces claires.
→ Application : aucune fonction ne dépasse ~30-40 lignes sans être découpée.

### 3. DRY (Don't Repeat Yourself)
Éviter de dupliquer un même bout de code à plusieurs endroits. Centraliser la logique dans une seule fonction ou un seul composant réutilisable.
→ Application : avant de créer une fonction, vérifier si une fonction similaire existe déjà.

### 4. KISS (Keep It Simple, Stupid)
Toujours privilégier la solution la plus simple possible, plutôt qu'une solution complexe ou sur-ingénierée.
→ Application : interdiction d'introduire une librairie ou un pattern complexe pour un besoin simple.

### 5. YAGNI (You Aren't Gonna Need It)
Ne développer une fonctionnalité que lorsqu'elle est réellement nécessaire, pas par anticipation d'un besoin hypothétique.
→ Application : ne jamais ajouter de fonctionnalité non demandée, même si elle semble "utile".

### 6. Responsabilité unique
Chaque fonction, classe ou module ne doit avoir qu'une seule raison de changer.
→ Application : si une fonction fait "et X et Y", elle doit être scindée en deux.

### 7. Principe ouvert-fermé
Le code doit être ouvert à l'extension mais fermé à la modification.
→ Application : ajouter une fonctionnalité ne doit pas nécessiter de réécrire du code existant qui fonctionne déjà.

### 8. Inversion des dépendances
Les composants de haut niveau ne doivent pas dépendre de détails techniques de bas niveau, mais d'une abstraction commune.
→ Application : dépendre d'une interface définie, pas d'appels dispersés directement à une implémentation concrète.

### 9. Gestion des erreurs
Anticiper que les choses peuvent mal se passer (entrées invalides, pannes réseau, fichiers manquants) et y répondre proprement.
→ Application : voir règles précises dans la Partie B.

### 10. Tests automatisés
Écrire du code qui vérifie automatiquement le bon fonctionnement du programme, pour détecter rapidement une régression.
→ Application : voir TESTING.md pour la stratégie complète.

### 11. Contrôle de version
Garder un historique complet des modifications, permettre de revenir en arrière et de collaborer sans conflit.
→ Application : commit après chaque fonctionnalité stable, jamais un commit géant en fin de session.

---

## Partie B — Règles concrètes du projet

### Nommage
**Tout le vocabulaire métier est en français**, identifiants compris.
- Variables et fonctions : `camelCase` pour les variables et paramètres (`etablissementId`, `maintenant`), champs privés `_camelCase` (`_registre`) ; méthodes `PascalCase` en verbe (`ObtenirParIdAsync`, `VerifierPerimetreEnseignantAsync`), suffixe `Async` pour toute méthode asynchrone.
- Composants : classes `PascalCase` ; écrans `<Ecran>View` + `<Ecran>ViewModel` ; cas d'usage `<Verbe><Objet>Command` / `…Handler` / `…Validator` ; services du poste `Service<Objet>Local` ; interfaces préfixées `I` (`IEnseignantRepository`).
- Fichiers : un type principal par fichier, nom du fichier = nom du type.
- Tables base de données : `snake_case` singulier (`eleve`, `periode_notation`, `changement_sortant`), colonnes `snake_case` (`etablissement_id`) ; nom de table de synchro en minuscules collées (`periodenotation`).
- Constantes globales : `PascalCase` (`LongueurMin`, `MaxChangementsParEnvoi`), regroupées dans des classes statiques dédiées (`ReglesMotDePasse`, `PolitiqueConnexion`, `ActionsAudit`).

### Style de code
- Indentation : 4 espaces.
- Guillemets : doubles pour les chaînes ; chaînes brutes `"""…"""` pour le SQL multi-ligne.
- Point-virgules : oui (C#) ; espaces de noms au niveau fichier (`namespace X;`).
- Longueur de ligne max : environ 150 caractères (usage actuel du code).
- Formatter / Linter : `dotnet format` ; analyseurs .NET ; nullable activé ; avertissements de build à ne pas augmenter.

### Patterns à utiliser
- Clean Architecture : Domaine sans dépendance, Application (MediatR) au-dessus, Infrastructure et Api en bord.
- Un handler MediatR par cas d'usage, validé par FluentValidation à l'entrée.
- MVVM avec `[ObservableProperty]` et `[RelayCommand]` (CommunityToolkit.Mvvm) ; injection de dépendances, jamais de `new Service…()` direct dans un ViewModel.
- Archivage doux (`MarquerSupprime` / `Restaurer`), jamais de suppression physique ; filtre Actifs / Archivés / Tous.
- Traçabilité dans `JournalAudit` (qui, quoi, quand, ancienne et nouvelle valeur).
- Règle métier écrite une fois dans le Domaine et appelée par le poste **et** le serveur (exemples : `MoteurBulletin`, `ReglesMotDePasse`, `PerimetreEnseignant`).
- Toute nouvelle table : synchronisée, déclarée dans `DroitsPoussee` (le test `Chaque_table_synchronisee_a_une_decision_ecrite` l'impose), migrée sans perte.
- Comparaison de secrets en temps constant (`CryptographicOperations.FixedTimeEquals`).

### Patterns à éviter
- Masquer un bouton comme seule protection : le droit est toujours revérifié côté serveur.
- Valeur écrite en dur (année scolaire, couleur, taille, texte factice).
- Message technique montré à l'utilisateur (exception, SQL, identifiant).
- Logique métier dans un contrôleur ou dans une vue.
- Requête SQL concaténée avec une entrée utilisateur (toujours paramétrée ou EF).
- Secret dans le dépôt, même « de test » hors `appsettings.Development.json`.
- `.Result` / `.Wait()` sur une tâche (risque de blocage du thread UI Avalonia).

### Commentaires
- En **français**.
- Commentaires XML `/// <summary>` sur les types et méthodes publics, qui expliquent le **pourquoi** (règle métier, décision, piège évité), avec référence à la section de `RAPPORT.md` ou au point d'audit (`AUDIT Y5`, `RAPPORT.md §144`).
- Pas de commentaire qui répète le code.

### Gestion des erreurs
- **Domaine** : `DomainException` avec un message destiné à l'utilisateur.
- **Application** : exceptions spécifiques (`IdentifiantsInvalidesException`, `RessourceReferenceeIntrouvableException`…), traduites par `GestionnaireExceptionsGlobalMiddleware` en code HTTP + `{ "erreur": "…" }`.
- Erreur inattendue : 500 « Une erreur interne est survenue. », détail dans les journaux (`ILogger`, propriétés structurées) seulement.
- **Poste** : chaque action affiche un message de succès et un message d'échec propres à l'action (`TraducteurErreurs.VersMessageHumain`) ; message de validation à côté du champ concerné ; un bouton indisponible affiche sa raison.
- Une ressource d'une autre école répond comme « introuvable » (ne jamais révéler qu'elle existe).

### Outils de qualité déjà en place
- `dotnet format`, analyseurs .NET, nullable.
- Suites de tests xUnit à chaque couche (voir `TESTING.md`).
- Hooks de l'agent IA (plugin ECC : garde de faits, formatage, rappel de tests) ; interdictions dans `.claude/settings.json`.
- Revue de sécurité : `AUDIT.md`, scanner AgentShield, `dotnet list package --vulnerable`.
- Règles Git : jamais de force-push ni de réécriture de `main` ou `integration` ; ne jamais pousser si la compilation ou un test échoue ; message de commit qui cite le point traité.
