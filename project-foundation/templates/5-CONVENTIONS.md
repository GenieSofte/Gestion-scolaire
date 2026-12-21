# CONVENTIONS.md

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
- Variables et fonctions : 
- Composants : 
- Fichiers : 
- Tables base de données : 
- Constantes globales : 

### Style de code
- Indentation : 
- Guillemets : 
- Point-virgules : 
- Longueur de ligne max : 
- Formatter / Linter : 

### Patterns à utiliser
- 
- 

### Patterns à éviter
- 
- 

### Commentaires
[Langue, quand commenter, format des commentaires de fonction]

### Gestion des erreurs
[Approche uniforme : try/catch, format des messages d'erreur, logging]

### Outils de qualité déjà en place
[Linter, formatter, hooks de pré-commit]

---

## Partie C — Écriture du code (Ponytail) et gestion d'erreur

### Ponytail : le plus petit changement complet
1. Est-ce nécessaire ? Sinon, ne pas le faire et le dire en une ligne.
2. Existe-t-il déjà dans le projet (service, composant, règle) ? Le réutiliser.
3. Sinon bibliothèque standard, puis dépendance déjà installée. Jamais de nouvelle dépendance pour quelques lignes.
4. Paresseux sur la solution, jamais sur le changement : appelants, tests et données de test touchés sont mis à jour.
5. Jamais réduits : validation aux frontières, gestion d'erreur qui évite une perte de données, sécurité, accessibilité.
6. Un raccourci assumé porte un commentaire `shortcut: <limite>, <quand le revoir>`.

### Gestion d'erreur (leçon de l'audit RAPPORT.md §165)
- Attraper les VRAIES pannes de la couche utilisée (poste local : `SqliteException`, `DbUpdateException`, `IOException`), pas seulement les erreurs réseau.
- Une erreur n'est jamais transformée en liste vide ni en zéro : l'écran passe à l'état `Erreur` (voir DESIGN.md).
- Une seule fonction commune de traitement d'erreur ; pas de bloc `catch` recopié écran par écran.
- Pas de `async void` sans filet. Filet global : message clair + journal, jamais de fermeture brutale.
- Après une écriture d'argent ou de document officiel qui échoue à moitié : relire ce qui est enregistré avant de proposer de recommencer (pas de doublon).
