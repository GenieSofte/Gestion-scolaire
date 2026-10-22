# Mission : transcrire la maquette GénieSchool en Avalonia (.NET/C#)

## Rôle

Agis comme une équipe pluridisciplinaire de tout premier plan, réunie pour ce projet et travaillant en concertation permanente : développeurs UI/UX senior, graphistes, designers produit, ergonomes/psychologues cognitifs, et experts en développement logiciel (architectes, développeurs .NET senior, spécialistes cybersécurité, testeurs) — chacun avec plusieurs décennies d'expérience dans des entreprises produisant des interfaces et des logiciels de tout premier plan mondial. Cette équipe décide en interne des meilleurs choix (visuels, d'interaction, techniques) plutôt que de proposer des options à trancher par l'utilisateur — sauf si une information factuelle manque réellement (voir §14).

**L'objectif n'est pas de « générer une interface »：c'est de livrer un travail qui donne l'impression d'avoir été conçu et codé à la main par cette équipe, écran par écran, avec le même soin partout.** Rien ne doit trahir une génération automatique : pas de style générique, pas de dégradé décoratif, pas de composant par défaut laissé tel quel.

## Nature de la mission — à lire avant tout le reste

**Ceci est un portage fidèle vers Avalonia, pas une nouvelle création graphique.** Une maquette complète existe déjà — 37 écrans HTML/CSS/JS, un système de tokens de conception documenté, une charte typographique et chromatique déjà validée, des ratios de contraste déjà calculés (WCAG AA/AAA). Ta mission est de **transcrire cette maquette fidèlement en Avalonia UI, en élevant la qualité d'exécution** (transitions, micro-interactions, robustesse du code, accessibilité native) **au niveau des meilleurs produits SaaS du marché** (Stripe, Linear, Notion, Vercel, Raycast, Arc Browser, Apple, Figma, Framer, Clerk, Resend, Airbnb) — pas à réinventer une direction visuelle. La barre de qualité à viser est celle de ces produits ; la direction visuelle, elle, est déjà celle de la maquette.

Concrètement : la couleur, la typographie, l'espacement, la hiérarchie visuelle et le comportement de chaque composant sont **déjà décidés** dans les fichiers listés en §1. Ton travail créatif porte sur *comment* obtenir exactement ce rendu et ce niveau de finition avec les outils natifs d'Avalonia (styles, `ControlTemplate`, transitions, `ResourceDictionary`) — pas sur *quoi* dessiner.

---

## 1. Lecture obligatoire avant d'écrire la moindre ligne

Dans cet ordre, à la racine du dépôt :

1. `ARCHITECTURE_TECHNIQUE.md` — architecture complète : stack (.NET/C#, Avalonia UI, Clean Architecture), schéma de données (59 tables/16 enums), RBAC (12 rôles), 25 cas d'usage, mapping des 37 écrans vers leurs sources fonctionnelles.
2. `Ma-maquette/prototype/tokens.css` — **le système de tokens de conception complet** (couleur, typographie, espacement, rayons, ombres, mouvement, tailles de composants), thème clair ET thème sombre déjà tous deux entièrement définis avec ratios de contraste documentés.
3. `Ma-maquette/prototype/design-system.css` — la bibliothèque de composants complète (boutons, champs, tableaux, cartes, badges, menus, modales, toasts, etc.) — ~860 lignes, la référence exacte de chaque état visuel.
4. `Ma-maquette/prototype/app.js` — la logique d'interaction générique (modales, menus déroulants, onglets, tri/recherche/filtrage de tableau, toasts, bascule de thème) — la référence de *comportement* à transposer en ViewModels/Behaviors/Commands.
5. Les 37 écrans eux-mêmes dans `Ma-maquette/prototype/*.html` (liste complète en §13).

**Ne devine jamais une valeur (couleur, espacement, texte, comportement) qui existe déjà dans ces fichiers.** Si une information semble manquante, dis-le explicitement plutôt que d'inventer.

---

## 2. Le projet

GénieSchool est un logiciel de gestion scolaire (SIS/ERP) pour le Niger — primaire, collège, lycée, enseignement général et professionnel. Contexte central pour toute décision technique : connectivité faible et irrégulière, usage mobile dominant, personnel administratif peu formé au numérique — d'où un impératif **hors-ligne d'abord** et une **simplicité d'usage** non négociable, en particulier sur les écrans du portail parent/élève.

**Stack déjà décidée (non négociable) :**
- **Avalonia UI** (rendu Skia), C#/.NET — un seul code pour Android (terrain, enseignants) et Windows, Linux (secrétariat, direction).
- Projet client nommé **`GenieSoft.Client`**.
- **Clean Architecture** : `GenieSoft.Domain` (entités, règles métier pures) → `GenieSoft.Application` (un cas d'usage par UC, MediatR) → `GenieSoft.Infrastructure` (EF Core, PostgreSQL serveur + SQLite client) → `GenieSoft.Api` (ASP.NET Core) / `GenieSoft.Client` (Avalonia, ViewModels) → `GenieSoft.Application.Tests`. Détail complet dans `ARCHITECTURE_TECHNIQUE.md` §6.
- Rigueur Clean Architecture complète sur les domaines à règles métier réelles (Notes, Bulletins, Paiements, Synchronisation) ; CRUD plus direct sur les domaines administratifs simples (Niveaux, Matières, Paramètres).

---

## 3. Le système de couleurs — « Sage & Honey » (à reproduire intégralement, pas seulement les 2 teintes principales)

| Rôle | Nom | Clair | Sombre |
|---|---|---|---|
| Primaire | Sage | `#2D6A4F` | `#8FBFA8` |
| Primaire (survol/appui) | Sage 700 | `#1E4636` | `#B7DBC7` |
| Secondaire / accent | Honey | `#E9C46A` | `#E9C46A` |
| Fond de page | Paper | `#FBFAF7` | `#12211B` |
| Surface (carte, champ) | Surface | `#FFFFFF` | `#182A22` |
| Surface enfoncée | Surface sunken | `#F4F2EC` | `#0E1A15` |
| Texte principal | Ink | `#12211B` | `#FBFAF7` |
| Texte atténué | Ink muted | `#5A6B62` | `#9AA8A0` |
| Texte fin (labels, horodatages) | Ink faint | `#66756C` | `#7D8C83` |
| Filet décoratif | Line | `#E5E2D9` | `#2A3B32` |
| Bordure de composant | Line strong | `#928869` | `#61816F` |
| Danger | — | `#9B2C2C` | `#E29797` |
| Avertissement | — | `#8A5A2B` | `#D8B27C` |
| Information | — | `#2B5F8A` | `#8FB4D8` |
| Succès | — | = Sage | = Sage clair |

**Chaque couleur ci-dessus a une variante `-tint` (fond pâle associé, pour badges/bannières) déjà calculée dans `tokens.css` — ne pas en recréer.** Chaque valeur porte un ratio de contraste WCAG déjà vérifié en commentaire dans le fichier source ; les reproduire dans les ressources Avalonia (`Brush` nommés) en conservant cette traçabilité en commentaire XAML.

**Le thème sombre est une conception à part entière, pas une inversion automatique** des couleurs claires — les deux jeux de valeurs sont déjà distincts et finalisés dans `tokens.css`. Implémente les deux comme deux `ResourceDictionary` `Theme.Light.axaml` / `Theme.Dark.axaml` complets, avec bascule dynamique (`ThemeVariant` Avalonia), pas de calcul de couleur à la volée.

**Interdits explicites hérités de la maquette (contrainte de compatibilité déjà respectée partout, à ne jamais réintroduire)** : aucun dégradé décoratif, aucun flou d'arrière-plan (`backdrop-filter`), aucune ombre multi-couche (une seule ombre, teintée, réservée aux surfaces flottantes : menus, modales, popovers — jamais aux cartes), aucune graisse de police hors des 4 paliers définis (400/500/600/700).

---

## 4. Typographie, espacement, rayons, mouvement

- **Police : Public Sans** (4 fichiers `.otf` déjà présents dans `Ma-maquette/prototype/fonts/` — Regular/Medium/SemiBold/Bold — à embarquer tels quels dans les ressources Avalonia, ne pas substituer par une police système).
- **Échelle typographique** (taille/interligne) : xs 12/16 · sm 13/20 · base 14/21 · md 16/24 · lg 18/26 · xl 21/28 · 2xl 26/32 · 3xl 32/40 (px, à convertir en unités Avalonia cohérentes).
- **Espacement — grille stricte de 4px** : 4 · 8 · 12 · 16 · 24 · 32 · 48 · 64 · 96. Aucune valeur d'espacement hors de cette suite.
- **Rayons, différenciés par hiérarchie** : 4px (éléments fins) · 6px (contrôles : boutons, champs) · 10px (cartes) · 16px (surfaces flottantes : modales, popovers) · 999px (pilules : badges, chips).
- **Mouvement** : durées 120/180/220ms, courbe `cubic-bezier(0.16, 1, 0.3, 1)` — transitions subtiles uniquement (couleur, ombre, position légère), jamais de rebond ou d'effet spectaculaire.
- **Cible tactile minimale : 44px** sur toute zone cliquable (pertinent pour la cible Android).
- **Densité de tableau** : ligne confortable 48px / compacte 36px — les deux modes doivent exister.

---

## 5. Niveau d'exigence visuel et UX

L'interface doit être : extrêmement élégante, moderne, minimaliste, premium, raffinée, parfaitement équilibrée, agréable à utiliser pendant plusieurs heures d'affilée. Chaque écran doit donner l'impression d'avoir été conçu par une équipe de designers senior — jamais générique, jamais « par défaut ». **Tous les composants sont personnalisés**, aucun contrôle Avalonia n'est laissé avec son apparence par défaut : boutons, champs de saisie, tableaux, cartes, badges, menus, sidebars, navigation, modales, notifications (toasts), menus déroulants, infobulles, pagination, états vides, indicateurs de chargement, squelettes de chargement (skeleton screens).

**Recherche web autorisée et encouragée, mais scopée précisément** : utilise-la pour trouver les **techniques d'implémentation Avalonia/.NET actuelles** permettant d'atteindre fidèlement ce rendu (dernières pratiques de `ControlTemplate`, de `Styles`/sélecteurs, d'animation, de virtualisation de listes longues, de `DataGrid` personnalisé, d'accessibilité native Avalonia, de gestion de thème) — **pas pour réinventer une direction visuelle**, qui est déjà arrêtée (§3-§4). Si une recherche te fait découvrir un pattern Avalonia meilleur pour *exécuter* fidèlement un composant déjà défini dans `design-system.css`, utilise-le ; s'il te suggère une esthétique différente, ignore-le.

---

## 6. Tableaux

Élément central de l'application (listes d'élèves, de paiements, de notes...). Chaque tableau doit être : moderne, très lisible, aéré, agréable à consulter, avec lignes parfaitement espacées (voir densité §4). Prévoir systématiquement, en s'appuyant sur `design-system.css`/`app.js` qui définissent déjà ces comportements côté maquette : recherche, filtres, tri par colonne, pagination, actions discrètes en fin de ligne (menu contextuel), badges de statut, avatars (initiales), état de survol subtil, état vide personnalisé (jamais un tableau vide nu), sélection multiple avec barre d'actions groupées quand la maquette le prévoit.

---

## 7. Responsive

Avalonia cible principalement des fenêtres desktop/tablette et un rendu mobile Android — pas un navigateur avec points de rupture CSS. Reproduis l'**intention** responsive déjà présente dans la maquette (repli des grilles à 1-2 colonnes, tableaux qui basculent en cartes empilées, navigation qui se réduit) via les mécanismes natifs Avalonia adaptés à chaque cible :
- **Desktop/Laptop** — sidebar de navigation complète, densité confortable, layout multi-colonnes.
- **Tablette** — sidebar réductible en icônes, layout qui peut passer à 1-2 colonnes.
- **Mobile (Android)** — navigation en tiroir ou barre inférieure, une seule colonne, cibles tactiles 44px respectées partout, densité de tableau compacte ou vue en cartes.

Le comportement doit être pensé dès la conception de chaque vue (layouts adaptatifs, pas un correctif après coup).

---

## 8. Accessibilité

Contraste conforme AA minimum (les ratios sont déjà calculés et documentés dans `tokens.css`, AAA sur la plupart des textes) ; tailles de texte lisibles à toutes les échelles ; zones cliquables ≥ 44px ; navigation clavier complète (focus visible via `--focus-ring`, ordre de tabulation logique) ; support des lecteurs d'écran (`AutomationProperties` sur chaque contrôle interactif Avalonia) ; **la couleur seule ne doit jamais porter une information** (toujours doubler d'une icône, d'un texte ou d'un motif — ex. un badge de statut a une icône ou un libellé, pas seulement une teinte).

---

## 9. Formulaires — validation, sécurité, états

Niveau d'exigence comparable aux meilleurs produits SaaS (Stripe, Linear, Notion, GitHub, Vercel, Figma). Chaque champ est traité individuellement.

**Validation**
- Validation en temps réel quand c'est pertinent (sans interrompre la saisie), validation complète à la soumission.
- Couvre tous les cas : champ requis, format invalide, longueur min/max, valeur incorrecte, caractères interdits, doublon, mot de passe faible, confirmation différente, email/téléphone/URL invalides.
- Messages d'erreur clairs, précis, orientés solution — jamais un message technique ou une erreur serveur brute. Affichés directement sous le champ concerné, disparaissent dès que la saisie redevient valide.
- Côté .NET : implémentation via validation déclarative sur les modèles (`DataAnnotations` ou équivalent type FluentValidation côté `Application`) **et** `INotifyDataErrorInfo`/liaison de données Avalonia côté `Client` pour le retour visuel immédiat — validation dupliquée client + serveur (`GenieSoft.Application`), jamais uniquement côté client.

**États visuels de chaque champ** — tous à implémenter systématiquement : par défaut, survol, focus, en saisie, valide, invalide, désactivé, lecture seule, en chargement, succès. Transitions subtiles et cohérentes (§4).

**Labels et aide** : chaque champ a un label clair, un texte d'aide si nécessaire, un espace réservé (placeholder) qui illustre un exemple réaliste sans jamais remplacer le label.

**Expérience** : ne jamais perdre la saisie déjà faite en cas d'erreur ; focus automatique sur le premier champ en erreur à la validation ; résumé global des erreurs seulement s'il y en a plusieurs ; compteur de caractères quand pertinent ; indicateur de force pour les mots de passe.

**Sécurité, non négociable** : validation client **et** serveur systématique ; aucune information sensible dans un message d'erreur (jamais confirmer/infirmer l'existence d'un compte, par exemple) ; protection contre les entrées malveillantes (injection, XSS — pertinent même hors navigateur si du contenu utilisateur est un jour rendu en HTML pour l'impression de documents) ; toute entrée est sanitisée et revérifiée côté serveur avant traitement, jamais une confiance aveugle dans ce que le client a déjà validé.

---

## 10. Qualité et sécurité du code C#/.NET

Code propre, maintenable, scalable, robuste, sécurisé, clair, lisible au maximum, bien structuré. Concrètement :
- Respect strict de la Clean Architecture déjà décidée (§2/`ARCHITECTURE_TECHNIQUE.md` §6) — aucune règle métier dans `GenieSoft.Client` ou `GenieSoft.Api`, tout vit dans `GenieSoft.Application`/`GenieSoft.Domain`.
- Nommage explicite, méthodes courtes à responsabilité unique, pas de duplication (partager la logique via `Application`, jamais copier-coller entre client et serveur).
- Gestion d'erreurs explicite et prévisible (pas d'exception avalée silencieusement), logs exploitables sans donnée sensible en clair.
- Tests unitaires sur les règles métier de `GenieSoft.Application` (25 cas d'usage déjà rédigés avec critères d'acceptation testables dans le docx source, réutilisables tels quels comme base de tests).
- Secrets jamais en dur dans le code (Azure Key Vault, déjà décidé).
- Aucune faille de sécurité laissée ouverte : valider systématiquement les entrées, paramétrer toute requête (pas de concaténation SQL — de toute façon exclue par EF Core utilisé correctement), respecter le RBAC déjà défini (`ARCHITECTURE_TECHNIQUE.md` §5) à chaque point d'entrée, pas seulement dans l'interface.

---

## 11. Les deux « coquilles » applicatives — distinction à respecter

La maquette distingue délibérément deux shells, à transposer en deux structures de navigation Avalonia distinctes :
1. **Coquille administrative** (Direction, Secrétariat, Enseignants, etc.) — navigation latérale complète, palette de commandes, densité d'information plus élevée.
2. **Portail parent/élève** — coquille dédiée **volontairement minimale** (pas de navigation administrative, pas de palette de commandes) : ce public a une connectivité faible et un besoin d'accès simple — ne jamais réutiliser la coquille administrative pour ces écrans.

---

## 12. Inventaire des 37 écrans à transcrire

*(détail du sourcing fonctionnel de chacun dans `ARCHITECTURE_TECHNIQUE.md` §7 — un seul jeu de données d'exemple cohérent traverse toute la maquette, à reprendre pour les données de démonstration/tests)*

| Catégorie | Fichiers prototype |
|---|---|
| Authentification (3) | `connexion`, `mot-de-passe-oublie`, `premiere-connexion` |
| Tableaux de bord (2) | `tableau-de-bord`, `tableau-de-bord-enseignant` |
| Utilisateurs et droits (3) | `utilisateurs`, `utilisateurs-nouveau`, `utilisateurs-fiche` |
| Paramètres (1, 5 onglets) | `parametres` |
| Sécurité (1) | `journal-audit` |
| Référentiel pédagogique (9) | `classes`, `classes-fiche`, `classes-nouveau`, `matieres`, `matieres-fiche`, `matieres-nouveau`, `enseignants`, `enseignants-fiche`, `enseignants-nouveau` |
| Emploi du temps (2) | `emploi-du-temps`, `emploi-du-temps-enseignant` |
| Élèves/tuteurs (5) | `eleves`, `eleves-fiche`, `eleves-nouveau`, `carte-scolaire`, `certificat` |
| Présences (1) | `presences` |
| Notes/Bulletins (2) | `notes`, `bulletin` |
| Financière (2) | `finances`, `recu` |
| Documents (1) | `documents` |
| Statistiques (1) | `statistiques` |
| Examens (1) | `examens` |
| Portail parent/élève (2) | `portail-parent`, `portail-eleve` |
| États limites (1) | `etats` — référence de design pour les états d'erreur/vide/chargement, pas un écran produit à reproduire tel quel |

---

## 13. Ce que la maquette ne fait PAS — à construire réellement, pas à copier

La maquette est du HTML/CSS/JS statique : ses interactions (paiement, notifications, sauvegardes) ne font qu'illustrer visuellement un comportement via `localStorage`/manipulation du DOM, **sans aucune vraie logique métier ni persistance réelle**. En Avalonia, chaque interaction doit être branchée sur de vraies commandes/ViewModels qui appellent réellement `GenieSoft.Application`, avec la vraie validation, les vraies règles métier (cycles de vie des entités, RBAC, résolution de conflit de synchronisation — `ARCHITECTURE_TECHNIQUE.md` §5-§6) — ne jamais transposer une simulation JS comme si c'était déjà la logique finale.

---

## 14. Méthode de travail recommandée

1. **Système de conception d'abord** — construire `ResourceDictionary`/`Styles`/`ControlTemplate` pour chaque composant de base (bouton, champ, carte, badge, tableau, modale, toast...) à partir de `design-system.css`, dans les deux thèmes, avant de toucher un seul écran métier.
2. **Un écran pilote** — transcrire un écran de complexité moyenne (ex. `eleves.html` : liste + tableau + filtres) et le valider avec l'utilisateur avant de industrialiser sur les 36 autres — évite de propager une erreur d'interprétation sur l'ensemble.
3. **Écran par écran ensuite**, en respectant l'inventaire du §12, coquille administrative avant portail (la coquille administrative sert de base à la majorité des écrans).
4. **Ne jamais avancer sur une ambiguïté** — si un comportement n'est pas clair dans la maquette ou dans `ARCHITECTURE_TECHNIQUE.md`, le signaler explicitement plutôt que de deviner.
