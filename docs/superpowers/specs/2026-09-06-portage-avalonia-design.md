# Portage du prototype GénieSoft vers Avalonia — spécification de conception

**Date :** 6 septembre 2026
**Statut :** validé en séance (feuille de route, overlay maison, desktop d'abord)
**Périmètre :** frontend uniquement — transcription des 37 écrans du prototype HTML/CSS/JS en Avalonia UI

---

## 1. Objet

Transcrire fidèlement en Avalonia UI les 37 écrans du prototype `PLAN/prototype/`, en élevant la qualité d'exécution (transitions, micro-interactions, robustesse, accessibilité native) au niveau des meilleurs produits SaaS du marché.

**Ce n'est pas une création graphique.** La direction visuelle est arrêtée : couleur, typographie, espacement, hiérarchie et comportement de chaque composant sont figés dans les sources. Le travail de conception porte sur *comment* obtenir exactement ce rendu avec les mécanismes natifs d'Avalonia, jamais sur *quoi* dessiner.

**Critère de réussite :** un écran Avalonia et son homologue HTML, ouverts côte à côte à la même largeur et dans le même thème, sont indiscernables — mêmes couleurs, mêmes espacements, mêmes états, mêmes libellés.

---

## 2. Sources normatives, par ordre de préséance

| Rang | Source | Autorité sur |
|---|---|---|
| 1 | `PLAN/code-frontend.md` | La mission, les contraintes, le niveau d'exigence, la méthode |
| 2 | `PLAN/prototype/tokens.css` | Toute valeur de couleur, typo, espacement, rayon, mouvement, densité, dimension |
| 3 | `PLAN/prototype/design-system.css` | L'apparence exacte de chaque composant dans chacun de ses états |
| 4 | `PLAN/prototype/app.js` | Le comportement de chaque interaction générique |
| 5 | `PLAN/prototype/*.html` (37) | La composition de chaque écran et son contenu textuel |
| 6 | `PLAN/ARCHITECTURE_TECHNIQUE.md` §7 | Le sourcing fonctionnel de chaque écran (UC d'origine) |

**Règle absolue :** ne jamais deviner une valeur qui existe déjà dans ces fichiers. Si une information manque réellement, le signaler — ne pas inventer.

---

## 3. Contraintes non négociables

Héritées du brief et déjà respectées partout dans la maquette. Les réintroduire est un défaut de portage, pas un choix de style.

| Domaine | Contrainte |
|---|---|
| Décoration | Aucun dégradé décoratif · aucun flou d'arrière-plan · **une seule** ombre, teintée, réservée aux surfaces flottantes (menus, modales, popovers) — **jamais sur une carte** |
| Graisses | 400 / 500 / 600 / 700 uniquement. Aucune autre valeur |
| Espacement | Uniquement 4 · 8 · 12 · 16 · 24 · 32 · 48 · 64 · 96 px |
| Rayons | 4 (éléments fins) · 6 (contrôles) · 10 (cartes) · 16 (surfaces flottantes) · 999 (pilules) — différenciés par hiérarchie, jamais uniformisés |
| Police | Public Sans embarquée (4 fichiers). Aucune substitution par une police système |
| Thème sombre | Conception à part entière, pas une inversion. Deux dictionnaires complets, aucune couleur calculée au runtime |
| Contrôles | Aucun contrôle Avalonia ne conserve son apparence par défaut. Tous retemplatés |
| Accessibilité | AA minimum (ratios déjà calculés, à reporter en commentaire XAML) · cibles ≥ 44 px · focus visible partout · `AutomationProperties` sur chaque contrôle interactif · **la couleur ne porte jamais seule une information** |
| Coquilles | Coquille admin ≠ coquille portail parent/élève. Ne jamais réutiliser l'une pour l'autre |
| Mouvement | 120 / 180 / 220 ms, courbe `cubic-bezier(0.16, 1, 0.3, 1)`. Transitions subtiles : couleur, ombre, position légère. Jamais de rebond |
| Simulation | Les interactions JS du prototype sont des illusions DOM/`localStorage`. En Avalonia, ce sont de vraies Commands sur de vrais ViewModels |

---

## 4. Décisions techniques

Les huit points où CSS n'a aucun équivalent Avalonia direct. Chacun a le pouvoir de contaminer les 37 écrans s'il est tranché après coup — d'où leur résolution ici, avant la première ligne de XAML soigné.

### D1 — Icônes : extraction en `StreamGeometry`

**Décision.** Les 57 `<symbol>` de `icons.svg` sont convertis une fois en `StreamGeometry` nommées dans un `ResourceDictionary` (`Resources/Icons.axaml`), consommées par un contrôle `Icon` maison exposant `Data` et `Size`.

**Écarté :** `Avalonia.Svg.Skia` — dépendance externe, parsing au runtime, couleur non liable au thème.

**Conséquence.** Zéro dépendance ; la couleur se lie au thème comme n'importe quel `Brush` ; rendu net à toute échelle. Coût : un script de conversion à écrire une fois.

### D2 — Tableaux : contrôle `DataTable` maison, pas `DataGrid`

**Décision.** Un contrôle maison bâti sur `ItemsRepeater` virtualisé, avec deux `DataTemplate` — « ligne » et « carte » — échangés selon la classe de taille.

**Écarté :** `Avalonia.Controls.DataGrid`.

**Justification.** Le prototype exige simultanément recherche, tri par colonne, filtres, pagination, menu de ligne, badges, avatars-initiales, sélection multiple avec barre d'actions groupées, état vide personnalisé, **et le repli mobile en cartes empilées** (`design-system.css` §15). `DataGrid` est structurellement incapable du repli en cartes et son `ControlTemplate` est très coûteux à plier. Le contrôle maison répond du même coup au risque de performance Android documenté dans `ARCHITECTURE_TECHNIQUE.md` §1.

### D3 — Responsive : classes de taille sur la racine

**Décision.** Un behavior observe `Bounds.Width` de la fenêtre et pose une classe de style sur la racine visuelle : `expanded`, `medium` ou `compact`. Tout le responsive vit dans les `Styles` via des sélecteurs descendants — jamais dans le code-behind.

**Seuils, repris verbatim des media queries du prototype :**

| Classe | Largeur | Comportement (design-system.css §15) |
|---|---|---|
| `expanded` | > 1024 px | Sidebar complète (248 px) · `stat-grid` 4 colonnes · graphiques côte à côte |
| `medium` | 768 – 1024 px | Sidebar réduite aux icônes (72 px), libellés masqués · `stat-grid` 2 colonnes · graphiques 1 colonne · padding de page 16 px |
| `compact` | ≤ 767 px | Sidebar en tiroir (superposée, scrim, transition 220 ms) · topbar mobile collante · `stat-grid` 1 colonne · **tableaux en cartes empilées** · actions de ligne toujours visibles (pas de survol au doigt) · « tout sélectionner » masqué |

Les seuils 640 px et 480 px du prototype sont locaux à quelques écrans (grilles de page) ; ils sont traités écran par écran, pas au niveau de la coquille.

**Repli si mesure défavorable :** propriété attachée `SizeClass` + `Binding`, si les sélecteurs descendants coûtent trop cher au rendu.

### D4 — Modales : overlay maison, pas FluentAvalonia

**Décision.** Système d'overlay maison — scrim, modale, popover, infobulle, toast — construit à partir de `design-system.css` §11.

**Révision d'une décision antérieure.** `RESUME_SESSION_2026-09-05.md` §3 actait `ContentDialog` de FluentAvalonia pour toutes les modales.

**Correction factuelle (vérifiée le 6 septembre 2026).** Un premier argument avancé en séance — « FluentAvalonia ne publie pas pour Avalonia 12 » — est **faux**. `FluentAvaloniaUI` 3.1.0, publié le 22 août 2026, cible `net10.0` et dépend d'`Avalonia [12.1.0, )`. Le paquet est donc parfaitement utilisable ici.

**La décision tient néanmoins, sur deux arguments qui, eux, sont vérifiés :**
1. `design-system.css` §11 spécifie déjà intégralement scrim, modale, popover, infobulle et toast comme **un seul langage visuel**. Adopter `ContentDialog` obligerait à le retemplater entièrement pour retrouver ce rendu — et ne couvrirait toujours ni les toasts, ni les popovers, ni les infobulles.
2. `FluentAvaloniaUI` 3.1.0 tire en dépendances transitives `Avalonia.Controls.DataGrid` et `Avalonia.Controls.ColorPicker` — dont le `DataGrid` que D2 écarte explicitement.

Payer une dépendance dont l'apport principal serait retemplaté de bout en bout est un mauvais échange.

**Conséquence.** Zéro dépendance, rendu exact, et le même système sert les toasts, popovers et infobulles qui partagent déjà ce langage visuel dans la maquette.

### D5 — Police : vérification OTF avant tout le reste

**Décision.** Les 4 `.otf` Public Sans sont embarqués comme `AvaloniaResource` et référencés en `avares://`. Le rendu est vérifié en phase 0 sur desktop, puis sur appareil.

**Risque.** Le support OTF/CFF d'Avalonia est moins garanti que celui de TTF. **Repli :** conversion OTF → TTF, sans perte de dessin. Aucune substitution par une police système n'est acceptable.

### D6 — Graphiques : `Path` dessinés à la main

**Décision.** Le donut et la courbe multi-séries sont reproduits en `Path` Avalonia, à partir de la géométrie SVG existante du prototype.

**Écarté :** LiveCharts, OxyPlot — ils imposeraient leur propre esthétique, exactement ce que le brief interdit.

### D7 — Données : jeu de démonstration en mémoire

**Décision.** `GenieSoft.Client` ne référence ni `Application`, ni `Infrastructure`, ni `Domain`. Les ViewModels sont alimentés par un service `IDonneesDemo` dont l'unique implémentation est en mémoire.

**Le jeu de données reproduit exactement celui du prototype** : Aminata Souleymane (3ème A), Zeinabou Moussa, Amadou Souley (Directeur + Comptable), Halima Garba, Souleymane Hassane, Ibrahim Moussa, les 12 enseignants réels, les numéros de reçus séquentiels (REC-2026-000119…), la moyenne 13,60/20, le rang 6e/40. **Zéro nom inventé**, même discipline que la maquette.

**La couture est le point du design qui compte.** Les ViewModels dépendent de l'interface, jamais de l'implémentation : quand le backend arrivera, seule la source de données change, aucune vue n'est touchée.

### D8 — Organisation du code client

Conforme à `PLAN/code-backend.md` §7.

```
GenieSoft.Client/
├── Resources/
│   ├── Theme.Light.axaml      // tous les tokens couleur, thème clair
│   ├── Theme.Dark.axaml       // tous les tokens couleur, thème sombre
│   ├── Typography.axaml       // les 8 paliers + les 4 graisses
│   ├── Dimensions.axaml       // espacement, rayons, densité, dimensions de composants
│   ├── Motion.axaml           // les 3 durées + la courbe
│   ├── Icons.axaml            // les 57 StreamGeometry
│   └── Controls/              // un fichier de Styles par composant
├── Controls/                  // contrôles maison (Icon, DataTable, Badge, Toast…)
├── Behaviors/                 // équivalents des comportements d'app.js
├── Converters/
├── Views/                     // Shell, Authentification, TableauxDeBord,
│                              // ReferentielPedagogique, ElevesTuteurs, Suivi,
│                              // Financiere, Administration, Securite, Parametres, Portail
├── ViewModels/                // arborescence miroir de Views/
└── Services/
    ├── NavigationService.cs
    ├── ThemeService.cs
    └── DonneesDemo.cs
```

---

## 5. Le socle de tokens

Traduction 1:1 de `tokens.css`. Chaque valeur est reprise verbatim ; chaque ratio de contraste documenté dans le CSS est reporté en commentaire XAML pour conserver la traçabilité.

### 5.1 Couleur — thème clair / thème sombre

| Rôle | Clair | Sombre |
|---|---|---|
| Paper (fond de page) | `#FBFAF7` | `#12211B` |
| Surface | `#FFFFFF` | `#182A22` |
| Surface sunken | `#F4F2EC` | `#0E1A15` |
| Ink | `#12211B` (15.98:1 — AAA) | `#FBFAF7` |
| Ink muted | `#5A6B62` (5.42:1 — AA) | `#9AA8A0` |
| Ink faint | `#66756C` (4.65:1 — AA) | `#7D8C83` |
| Line | `#E5E2D9` | `#2A3B32` |
| Line strong | `#928869` (3.53:1 — AA composant) | `#61816F` |
| Sage 600 (primaire) | `#2D6A4F` (6.12:1 — AA) | `#8FBFA8` |
| Sage 700 (survol/appui) | `#1E4636` | `#B7DBC7` |
| Honey (accent) | `#E9C46A` | `#E9C46A` |
| Danger | `#9B2C2C` (7.21:1 — AAA) | `#E29797` |
| Avertissement | `#8A5A2B` (5.62:1 — AA) | `#D8B27C` |
| Information | `#2B5F8A` (6.48:1 — AA) | `#8FB4D8` |
| Succès | `= Sage 600` | `= Sage clair` |

Chaque couleur sémantique possède sa variante `-tint` (fond pâle pour badges et bannières), déjà calculée dans `tokens.css` — à reprendre, jamais à recalculer.

**Quatre valeurs volontairement hors du système sémantique**, à ne pas rendre théma-réactives : les nuances du sélecteur de thème (`--swatch-light-*`, `--swatch-dark-*`) et le panneau de marque des écrans d'authentification (`--auth-brand-bg: #1E4636`, `--auth-brand-fg: #FBFAF7`). Un panneau de marque ne s'inverse pas comme une surface ordinaire — c'est la correction d'un bug réel trouvé en construisant l'authentification.

Valeurs d'état : focus `#2D6A4F` · sélection `#EAF2ED` · fond désactivé `#F4F2EC` · texte désactivé `#A9B3AC` (1.93:1, sous AA — volontaire, WCAG 1.4.3 exempte le texte d'un composant désactivé) · scrim `rgba(18,33,27,0.32)`.

Ombres : `shadow-float` = `0 8px 24px rgba(18,33,27,0.14)` · `shadow-modal` = `0 16px 40px rgba(18,33,27,0.20)`. Réservées aux surfaces flottantes.

### 5.2 Typographie

Public Sans. Graisses 400 / 500 / 600 / 700.

| Palier | Taille / interligne |
|---|---|
| xs | 12 / 16 |
| sm | 13 / 20 |
| base | 14 / 21 |
| md | 16 / 24 |
| lg | 18 / 26 |
| xl | 21 / 28 |
| 2xl | 26 / 32 |
| 3xl | 32 / 40 |

### 5.3 Dimensions de composants

Reprises verbatim de `tokens.css` — toute taille qui se répète est un token, jamais un littéral :

`control-h` 38 · `control-h-sm` 32 · icônes 14/16/20/24/48 · avatars 24/32/56/96 · `sidebar-w` 248 · `sidebar-w-collapsed` 72 · `brand-mark` 32 · switch 40×24, pouce 18 · case à cocher 18 · `content-max` 1280 · `search-field-w` 280 · `toast-w` 340 · `empty-max` 360 · `form-w` 360 · `modal-w` 480 · `modal-w-lg` 640 · `dropdown-w-min` 200 · `palette-w` 560 · `table-min-w` 720 · donut 120, épaisseur 14 · hauteur d'en-tête de tableau 40 · `settings-nav-w` 220 · `param-input-w` 160 · aperçu de thème 88×60 · hauteur max de la liste de palette 360.

Densité de tableau : ligne confortable **48 px**, compacte **36 px** — les deux modes doivent exister. Cible tactile : **44 px** minimum.

---

## 6. Inventaire des composants — les 16 sections de `design-system.css`

260 classes CSS distinctes. Construction **dans l'ordre des dépendances**, pas dans l'ordre du fichier.

| Groupe | Sections | Contenu |
|---|---|---|
| Primitives | 1, 2, 5, 6, 7 | Reset/base, typographie, boutons (toutes variantes), champs de saisie, badges et pastilles de statut |
| Conteneurs | 4, 8 | En-tête de page, cartes, stat-cards, graphiques (courbe, donut), mise en page 2 colonnes de tableau de bord |
| Structures | 9, 10 | `data-table`, `simple-table`, grille d'emploi du temps, liste condensée « aujourd'hui », onglets |
| Surfaces flottantes | 11 | Modale, popover, infobulle, toast |
| États système | 12 | Vide, chargement, squelette, erreur, interruption pleine page |
| Coquilles | 3, 16 | Coquille d'application (sidebar + contenu), écrin d'authentification |
| Spécialisés | 13, 14 | Fiche détail (élève, enseignant…), documents imprimables (bulletin, reçu) |
| Adaptatif | 15 | Responsive — traité par D3 |

**Interdit explicite hérité (§12) :** pas de balayage en dégradé pour les squelettes de chargement — non portable en Avalonia, déjà exclu de la maquette.

---

## 7. Inventaire comportemental — les 25 fonctions d'`app.js`

Les **36 attributs `data-*`** du prototype constituent la spécification comportementale et la liste de contrôle d'exhaustivité du portage. Chacun devient un Behavior, une Command ou une propriété de ViewModel.

| Comportement | Attributs pilotes | Transposition Avalonia |
|---|---|---|
| Bascule de thème | `data-theme`, `data-theme-toggle`, `data-theme-toggle-label` | `ThemeService` + `ThemeVariant` |
| Sidebar | `data-sidebar-open`, `data-sidebar-close`, `data-sidebar-collapse` | État de la coquille + classes de taille (D3) |
| Menus déroulants | `data-dropdown-trigger` | `Popup` retemplaté, fermeture mutuelle |
| Modales | `data-modal-open`, `data-modal-close`, `data-autofocus` | Overlay maison (D4) |
| Modales d'édition | `data-edit-modal`, `data-edit-title`, `data-edit-save`, `data-edit-*` | Behavior générique de pré-remplissage — 36 boutons déjà câblés |
| Palette de commandes | — | Overlay + filtrage, largeur 560, liste max 360 |
| Toasts | — | Pile de toasts, largeur 340, auto-fermeture 5 s |
| Tableaux | `data-table`, `data-table-search`, `data-table-search-clear`, `data-table-count`, `data-sort-key`, `data-sort-value`, `data-empty-row`, `data-field` | Contrôle `DataTable` (D2) |
| Sélection multiple | `data-select-all`, `data-bulk-bar`, `data-bulk-count`, `data-bulk-clear` | Sélection dans le ViewModel + barre d'actions groupées |
| Onglets | `data-tabs`, `data-tabs-scope`, `data-tab-target`, `data-tab-panel` | `TabControl` retemplaté, **avec lien profond par ancre** (`presences#registre`, `notes#bulletins`) |
| Champs mot de passe | `data-password-toggle` | Behavior de révélation |
| Chips / pagination | `data-value`, `data-href` | Contrôles dédiés |
| Démo de synchronisation | `data-sync-demo`, `data-sync-label` | Command simulée (état visuel uniquement) |

---

## 8. Les 37 écrans, par famille de portage

L'ordre est celui de l'industrialisation : chaque famille amortit la machinerie de la précédente.

| # | Famille | Écrans | Mutualise |
|---|---|---|---|
| Pilote | Liste de référence | `eleves` | Tout le `DataTable` |
| 1 | Listes | `enseignants`, `matieres`, `classes`, `utilisateurs` | Le `DataTable` du pilote |
| 2 | Fiches | `eleves-fiche`, `enseignants-fiche`, `matieres-fiche`, `classes-fiche`, `utilisateurs-fiche` | La mise en page §13 |
| 3 | Formulaires | `eleves-nouveau`, `classes-nouveau`, `enseignants-nouveau`, `matieres-nouveau`, `utilisateurs-nouveau` | La recette `.page--form` + validation |
| 4 | Tableaux de bord | `tableau-de-bord`, `tableau-de-bord-enseignant`, `statistiques` | Les graphiques `Path` (D6) |
| 5 | Suivi | `presences`, `notes`, `examens`, `emploi-du-temps`, `emploi-du-temps-enseignant` | Les grilles |
| 6 | Finances & documents | `finances`, `recu`, `bulletin`, `certificat`, `carte-scolaire`, `documents` | Le gabarit `.doc-sheet` §14 |
| 7 | Authentification | `connexion`, `mot-de-passe-oublie`, `premiere-connexion` | L'écrin auth §16 |
| 8 | Portail | `portail-parent`, `portail-eleve` | La coquille portail |
| 9 | Le reste | `parametres` (5 onglets, 801 lignes), `journal-audit`, `etats` | Tout le reste |

`etats` est une référence de design pour les états d'erreur / vide / chargement, pas un écran produit à reproduire tel quel.

---

## 9. Les 7 phases

Principe directeur : **rien de soigné avant que le socle soit prouvé ; rien d'industrialisé avant qu'un pilote soit validé.**

### Phase 0 — Lever les verrous techniques
Un banc d'essai unique, laid mais probant, démontrant les cinq décisions les plus risquées — D5 (police embarquée qui s'affiche), D1 (une icône en `StreamGeometry`), D2 (500 lignes qui défilent sans à-coup), D4 (une modale maison), D6 (un `Path` de donut) — plus la bascule clair/sombre, qui conditionne toute la phase 1. D3 (responsive) est prouvé en phase 3, avec la coquille qui en dépend.
**Porte :** captures d'écran des 6 démonstrations sur desktop. Un verrou qui résiste se retranche ici, pas dans trois semaines.

### Phase 1 — Le socle de tokens
`Theme.Light.axaml`, `Theme.Dark.axaml`, `Typography.axaml`, `Dimensions.axaml`, `Motion.axaml`, traduits 1:1 de `tokens.css`, ratios de contraste conservés en commentaire.
**Porte : une galerie de tokens** — un écran affichant chaque token dans les deux thèmes. C'est ainsi qu'on attrape une valeur fausse avant qu'elle soit dans 37 fichiers.

### Phase 2 — La bibliothèque de composants
Les 16 sections, dans l'ordre des dépendances (§6).
**Porte : un catalogue de composants** — chaque composant dans **chacun de ses états** (défaut, survol, focus, appui, désactivé, invalide, lecture seule, chargement, succès), × 2 thèmes, × 3 classes de taille. C'est le livrable le plus rentable du projet : il prouve la fidélité des 260 classes sans ouvrir un écran métier, et devient la référence de non-régression.

### Phase 3 — Les deux coquilles et la navigation
Coquille admin (sidebar réductible, topbar mobile, tiroir, palette de commandes, nav complète, bascule de thème) ; coquille portail (topbar minimale, sélecteur d'enfant). `NavigationService`, `ViewLocator`, behavior de classes de taille.
**Porte :** navigation réelle entre 3 écrans bouchons, aux 3 classes de taille.

### Phase 4 — L'écran pilote `eleves`
Prescrit par `code-frontend.md` §14.2. `eleves.html` concentre table + recherche + filtres + tri + pagination + badges + menu de ligne + sélection multiple + état vide + repli mobile + toast de retour de création.
**Porte : comparaison côte à côte contre le HTML, 3 largeurs × 2 thèmes, validée par le partenaire humain.** Rien ne démarre tant que le pilote n'est pas déclaré juste. C'est la porte qui empêche une erreur d'interprétation de se propager 36 fois.

### Phase 5 — Industrialisation par familles
Les 9 familles du §8, dans l'ordre. Chaque famille est une tâche avec sa propre revue.

### Phase 6 — Finition transversale
Balayage accessibilité (`AutomationProperties`, ordre de tabulation, focus visible partout, aucune information portée par la seule couleur) · clavier complet (palette, Échap ferme l'overlay du dessus, Entrée soumet) · mouvement vérifié aux 3 durées et à la bonne courbe, sans rebond · passe appareil (cibles 44 px, densité compacte, nav en tiroir) · **mesure de performance sur matériel bas de gamme réel** — risque n°1 identifié par `ARCHITECTURE_TECHNIQUE.md` §1.

---

### Découpage en plans d'implémentation

37 écrans ne tiennent pas dans un seul plan exécutable. Ce spec se décompose en **quatre plans successifs**, chacun produisant un logiciel qui fonctionne et se vérifie seul :

| Plan | Couvre | Livrable vérifiable |
|---|---|---|
| **P1 — Socle de ressources** | Phases 0 (partielle), 1 | Banc d'essai + galerie de tokens |
| **P2 — Composants** | Phase 0 (solde), 2 | Verrous D2/D4/D6 + catalogue de composants |
| **P3 — Coquilles et pilote** | Phases 3, 4 | Navigation réelle + l'écran `eleves` validé côte à côte |
| **P4 — Industrialisation** | Phase 5 | Les 36 écrans restants, une famille par tâche |
| **P5 — Finition** | Phase 6 | Passes accessibilité, clavier, mouvement, appareil, performance |

**Correction, après exécution de P1.** Ce découpage donnait à P1 les phases 0, 1
*et 2*. P1 n'a livré que les phases 0 (partielle) et 1 : le catalogue de
composants n'y est pas, et trois des six verrous de la phase 0 restent à
prouver — **D2** (performance d'une liste longue), **D4** (overlay maison) et
**D6** (donut en `Path`). D2 est le risque technique numéro un du projet selon
`ARCHITECTURE_TECHNIQUE.md` §1 ; le laisser glisser sans le dire était un
défaut de ce spec.

Les plans sont donc renumérotés ci-dessus plutôt que de laisser P1 porter une
promesse qu'il n'a pas tenue. **P2 solde la phase 0 avant de construire le
catalogue** : chaque verrou restant y est prouvé par le composant réel qui en
dépend, comme P1 l'a fait pour D1 et D5.

Chaque plan est écrit au moment de l'attaquer, en s'appuyant sur ce qui a réellement été construit au plan précédent — pas quatre plans écrits d'avance sur des hypothèses.

---

## 10. Stratégie de vérification

| Objet | Méthode |
|---|---|
| Logique de ViewModel (tri, filtre, recherche, pagination, validation de formulaire, sélection multiple) | Tests unitaires xUnit, en TDD |
| Fidélité visuelle | Capture d'écran comparée à l'écran HTML de référence, à la même largeur et dans le même thème |
| Thème sombre | Chaque écran vérifié dans les deux thèmes avant d'être déclaré fini |
| Responsive | Chaque écran vérifié aux 3 classes de taille |
| Accessibilité | Parcours clavier complet + `AutomationProperties` présentes sur chaque contrôle interactif |
| Performance | Défilement d'une liste longue mesuré, desktop puis appareil |

Le TDD s'applique aux ViewModels, qui portent de la vraie logique testable. La fidélité visuelle se vérifie par comparaison d'images — ce point est énoncé explicitement plutôt que de prétendre que le TDD couvre du XAML.

**Outillage de capture (vérifié le 6 septembre 2026).** `Avalonia.Headless` et `Avalonia.Headless.XUnit` existent en **12.1.2**, exactement la version du projet. Ils permettent d'instancier un contrôle, de le rendre hors écran et d'en écrire un PNG **depuis un test** — sans serveur d'affichage, de façon déterministe et reproductible. C'est le mécanisme retenu pour produire les captures de comparaison : la galerie de tokens, le catalogue de composants et chaque écran porté s'exportent en images par une commande, au lieu de dépendre d'une capture manuelle. Un serveur X11 est également disponible sur la machine (`DISPLAY=:0`, `gnome-screenshot`) pour l'inspection interactive, mais il n'est pas le mécanisme de vérification.

---

## 11. Hors périmètre

- Toute logique métier réelle (règles de notation, cycles de vie d'entités, RBAC, synchronisation) — le client ne référence aucune couche métier.
- Toute persistance (SQLite, PostgreSQL, EF Core).
- L'API et le protocole de synchronisation.
- Les 4 points ouverts du modèle de données (`ARCHITECTURE_TECHNIQUE.md` §8) — sans effet sur le portage frontend.
- Les fonctionnalités absentes du prototype : onglet « Notifications » des Paramètres, confirmations génériques Archiver/Désactiver/Supprimer, logo sur `carte-scolaire`. Elles sont documentées comme absentes dans `RESUME_SESSION` ; le portage reproduit le prototype tel qu'il est, il ne le complète pas.

---

## 12. Risques

| Risque | Probabilité | Mitigation |
|---|---|---|
| Avalonia mobile moins éprouvé que Flutter/MAUI (risque assumé à l'échelle du projet) | Élevée | Mesure de performance sur matériel bas de gamme dès la phase 0, puis en phase 6 — pas juste avant la sortie |
| OTF non rendu correctement | Moyenne | Vérifié en phase 0 ; repli conversion TTF |
| Sélecteurs descendants trop coûteux pour le responsive | Faible | Repli propriété attachée + binding (D3) |
| Écart d'interprétation propagé sur 37 écrans | Moyenne | La porte du pilote (phase 4) existe précisément pour ça |
| Dérive du rendu entre écrans d'une même famille | Moyenne | Le catalogue de composants (phase 2) sert de référence de non-régression |
