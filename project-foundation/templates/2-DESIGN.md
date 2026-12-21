# DESIGN.md

## Principes directeurs
[2-3 mots-clés qui orientent tout le design, ex : épuré, rapide, mobile-first]

## Charte graphique
- Primaire : 
- Secondaire : 
- Succès / Erreur : 
- Fond / Texte : 
- Police(s) et tailles : 
- Grille / espacements : 

## Composants UI réutilisables
[Décrire une fois chaque composant récurrent pour qu'il ne soit jamais réinventé]
- Bouton primaire : 
- Bouton secondaire : 
- Carte : 
- Champ de formulaire : 

## Wireframes des écrans clés
[Description textuelle ou schéma simple de chaque écran principal]

### Écran : [nom]
- Haut : 
- Centre : 
- Bas : 

## Parcours utilisateur principal
[La séquence d'écrans pour accomplir l'action clé du produit]

## Responsive / plateformes cibles
[Mobile d'abord ou desktop d'abord, comportement selon la taille d'écran]

## Accessibilité minimale
[Contraste, taille de police, navigation clavier]

---

## États d'un écran (obligatoire pour chaque écran, liste, modale)
Un écran a **4 états, jamais 2** : `Chargement`, `Vide`, `Erreur`, `Contenu`. « Vide » et « Erreur » ne se ressemblent JAMAIS : une panne affichée comme « Aucun élève » pousse à ressaisir (doublons). Un seul composant commun affiche l'état exposé par le ViewModel ; aucun écran ne réinvente le sien.

| Situation | Indicateur | Règle |
|---|---|---|
| Réponse < 300 ms | Rien | Délai de 300 ms avant d'afficher ; une fois visible, minimum 500 ms (pas de clignotement) |
| Premier chargement d'une liste, d'un tableau, de cartes | Squelette | Reprend la VRAIE mise en page (colonnes, hauteurs) : rien ne saute à l'arrivée des données |
| Actualisation de données déjà affichées | Données gardées + « Mise à jour… » discret dans l'en-tête | L'écran ne se vide jamais |
| Bouton d'action (enregistrer, payer, verrouiller) | Roue DANS le bouton, libellé « Enregistrement… », bouton désactivé | Empêche le double clic (double paiement) |
| Opération longue mesurable (import, bulletins, export) | Barre déterminée + chiffres (« 112 / 340 élèves ») | Bouton Annuler si l'arrêt est sans risque |
| Opération longue non mesurable | Barre indéterminée + nom de l'étape | Jamais une roue seule plus de 10 s |
| Synchronisation en arrière-plan | Indicateur dans la barre d'état | Jamais bloquant |
| Démarrage, migration de la base | Écran de démarrage avec l'étape écrite | — |
| Modale | Titre tout de suite, squelette dans le corps | — |

**État Erreur** : dit ce qui s'est passé, ce qui est conservé, et propose « Réessayer ». **État Vide** : dit pourquoi c'est vide et propose l'action suivante (« Inscrire un élève »).

## Textes des champs (libellé, exemple, aide, erreur)
- Le **libellé reste toujours visible** au-dessus. Le texte dans le champ (placeholder) ne le remplace jamais : il disparaît dès la frappe.
- Le placeholder **montre un exemple du format**, pas une consigne : `Ex. : 77 123 45 67`, `JJ/MM/AAAA`, `Ex. : Diallo Aminata`. Interdit : « Entrez votre… », « John Doe », « exemple@mail.com ».
- Les **règles** vont dans une aide visible SOUS le champ (« 8 caractères minimum »).
- L'**unité** est hors du champ (suffixe `FCFA` fixe).
- La **recherche** dit sur quoi elle porte : `Nom, matricule ou classe`.
- L'**erreur dit quoi corriger** : « Le numéro doit avoir 9 chiffres (8 saisis) ». Jamais « Champ invalide ». Pas de rouge sur un champ encore vierge.
- Placeholder lisible : contraste ≥ 4,5:1.

| Écran | Champ | Libellé | Placeholder | Aide sous le champ | Message d'erreur |
|---|---|---|---|---|---|
| | | | | | |

## Ne pas faire générique (ni « fait par une IA »)
La charte (couleurs, police Public Sans, échelle d'arrondis, ombres) est dans `design-system.md` à la racine : c'est la référence, ne pas la recopier ici.

| Banni | À la place |
|---|---|
| Dégradé violet, verre dépoli, ombres sur les cartes | Couleurs du métier qui ont un sens (dû, payé, retard) ; ombres seulement sur ce qui flotte |
| Chiffres géants en vitrine, plusieurs polices | Hiérarchie des documents officiels (bulletin) ; chiffres tabulaires alignés |
| Page type SaaS : 4 cartes de chiffres + graphique décoratif | Écran construit autour de la tâche du jour (appel, encaissement, saisie des notes) ; tableaux denses comme un registre |
| Émojis comme icônes, icônes pleines et au trait mélangées | Une seule famille d'icônes au trait (`design-system.md`) |
| Animations décoratives, rebonds | Animations utiles seulement, < 150 ms |
| « Bienvenue 👋 », « Gérez facilement… », « Oups ! » | Mots du métier : « Solde dû », « Appel du matin », « Bulletin verrouillé » ; erreurs qui disent ce qui est arrivé et ce qui est conservé |
