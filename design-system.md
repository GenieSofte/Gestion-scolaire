# 🎨 Design System GénieSchool — « Sage & Honey »

> Référence visuelle du logiciel, à réutiliser pour le site web.
> Sources réelles : `PLAN/prototype/tokens.css`, `PLAN/prototype/design-system.css`, `PLAN/prototype/icons.svg`
> et leur traduction Avalonia dans `src/GenieSoft.Client/GenieSoft.Client/Resources/`.
> Pour le site : **copier `tokens.css` + `design-system.css` + `icons.svg`** — c'est déjà du web.

---

## 1. Identité
- **Nom visible** : GénieSchool (éditeur : GénieSoft).
- **Ton** : sobre, calme, institutionnel, rassurant. Vert sauge (confiance, école) + touche miel (chaleur).
- **Logo** (`src/GenieSoft.Client/GenieSoft.Client/Assets/Marque/`) :
  - `marque-couleur.png` — sur fond clair
  - `marque-inversee.png` — sur fond vert foncé `#1E4636`
  - `icone-application.png` — favicon / icône d'application

## 2. Couleurs

### Thème clair (par défaut)
| Rôle | Variable CSS | Hex | Usage |
|---|---|---|---|
| Fond de page | `--paper` | `#FBFAF7` | arrière-plan général (blanc cassé) |
| Surface | `--surface` | `#FFFFFF` | cartes, champs, modales |
| Surface enfoncée | `--surface-sunken` | `#F4F2EC` | survol, zones secondaires |
| Texte principal | `--ink` | `#12211B` | titres, texte (contraste 15.98:1) |
| Texte secondaire | `--ink-muted` | `#5A6B62` | descriptions (5.42:1) |
| Texte discret | `--ink-faint` | `#66756C` | placeholders, horodatages |
| Filet | `--line` | `#E5E2D9` | séparateurs décoratifs |
| Bordure forte | `--line-strong` | `#928869` | bordures de champs (3.53:1) |
| **Primaire** | `--sage-600` | `#2D6A4F` | boutons, liens, focus |
| Primaire foncé | `--sage-700` | `#1E4636` | survol, fond de marque |
| Teinte primaire | `--sage-tint` | `#EAF2ED` | sélection, badge succès |
| Teinte primaire forte | `--sage-tint-strong` | `#D7E8DE` | |
| **Accent miel** | `--honey` | `#E9C46A` | mise en avant ponctuelle |
| Texte sur miel | `--honey-ink` | `#5C4415` | |
| Teinte miel | `--honey-tint` | `#FBF3E0` | |
| Danger | `--danger` | `#9B2C2C` / teinte `#F7E9E9` | erreurs, suppression |
| Avertissement | `--warn` | `#8A5A2B` / teinte `#F5EBDF` | |
| Information | `--info` | `#2B5F8A` / teinte `#E8EFF5` | |
| Succès | `--success` | `#2D6A4F` / teinte `#EAF2ED` | |
| Désactivé | `--disabled-bg` / `--disabled-ink` | `#F4F2EC` / `#A9B3AC` | |
| Voile de modale | `--overlay-scrim` | `rgba(18,33,27,0.32)` | |

### Thème sombre (thème à part entière, pas une inversion)
| Rôle | Hex |
|---|---|
| paper / surface / sunken / raised | `#12211B` / `#182A22` / `#0E1A15` / `#1F332A` |
| ink / muted / faint | `#FBFAF7` / `#9AA8A0` / `#7D8C83` |
| line / line-strong | `#2A3B32` / `#61816F` |
| sage-600 / sage-700 / sage-tint | `#8FBFA8` / `#B7DBC7` / `#1E332A` |
| honey / honey-ink / honey-tint | `#E9C46A` / `#FBF3E0` / `#3A2F16` |
| danger / tint | `#E29797` / `#3A2020` |
| warn / tint | `#D8B27C` / `#3A2E1A` |
| info / tint | `#8FB4D8` / `#1C2C3A` |
| disabled bg / ink | `#1A2921` / `#52605A` |
| overlay-scrim | `rgba(4,10,7,0.55)` |

**Fixes dans les deux thèmes** : bloc de marque (écran de connexion) fond `#1E4636`, texte `#FBFAF7`.

## 3. Typographie
- **Police unique : [Public Sans](https://fonts.google.com/specimen/Public+Sans)** (licence OFL 1.1, fichiers dans `Assets/Fonts/`). Jamais de police système de substitution.
  - Web : `<link href="https://fonts.googleapis.com/css2?family=Public+Sans:wght@400;500;600;700&display=swap" rel="stylesheet">`
- **4 graisses seulement** : 400 Regular · 500 Medium · 600 SemiBold · 700 Bold.
- Chiffres tabulaires partout (`font-variant-numeric: tabular-nums`) — montants et notes alignés.

| Jeton | Taille / interligne (px) | Usage |
|---|---|---|
| `--text-xs` | 12 / 16 | aides, erreurs de champ |
| `--text-sm` | 13 / 20 | libellés, boutons petits |
| `--text-base` | 14 / 21 | texte courant (application) |
| `--text-md` | 16 / 24 | texte courant (site web conseillé) |
| `--text-lg` | 18 / 26 | sous-titres |
| `--text-xl` | 21 / 28 | titres de carte |
| `--text-2xl` | 26 / 32 | titres de page |
| `--text-3xl` | 32 / 40 | grand titre (héros du site) |

## 4. Espacements — grille de 4 px stricte
`--space-1` 4 · `--space-2` 8 · `--space-3` 12 · `--space-4` 16 · `--space-5` 20 · `--space-6` 24 · `--space-8` 32 · `--space-12` 48 · `--space-16` 64 · `--space-24` 96.
Aucune valeur hors de cette suite.

## 5. Rayons, ombres, animations
- **Rayons** (différents selon la hiérarchie) : `--radius-xs` 4 · `--radius-control` 6 (boutons, champs) · `--radius-card` 10 · `--radius-float` 16 (modales, menus) · `--radius-pill` 999 (badges).
- **Ombres** : une seule couche, **uniquement pour ce qui flotte** (menus, modales), jamais sur les cartes.
  - Flottant : `0 8px 24px rgba(18,33,27,0.14)` · Modale : `0 16px 40px rgba(18,33,27,0.20)`
- **Animations** : discrètes (couleur, ombre, léger déplacement), jamais de rebond.
  - Durées : rapide 120 ms · base 180 ms · lente 220 ms · courbe `cubic-bezier(0.16, 1, 0.3, 1)`.

## 6. Dimensions utiles
| Élément | Valeur |
|---|---|
| Hauteur bouton / champ | 38 px (petit : 32 px) |
| Cible tactile minimale | 44 px |
| Icônes | 14 · 16 · **20 (défaut)** · 24 · 48 px |
| Avatars | 24 · 32 · 56 · 96 px |
| Barre latérale | 248 px (repliée 72 px) |
| Largeur max du contenu | 1280 px |
| Modale | 480 px (large 640 px) |
| Lignes de tableau | 48 px confortable · 36 px compact · en-tête 40 px |

## 7. 🖼️ Bibliothèque d'icônes
- **Bibliothèque maison GénieSchool** — aucune bibliothèque externe (ni Lucide, ni Material, ni Fluent).
- **Source** : `PLAN/prototype/icons.svg` (sprite SVG, 61 symboles `i-…`) → convertie pour Avalonia dans `Resources/Icons.axaml` (69 clés `Icon…`) par l'outil `tools/GenieSoft.IconGen`.
- **Style** : grille 24 × 24, **au trait** — `fill: none; stroke: currentColor; stroke-width: 1.75; stroke-linecap: round; stroke-linejoin: round`. Les variantes `…Solid` sont pleines.
- **Usage web** :
  ```html
  <!-- inclure le contenu de icons.svg une fois dans la page, puis : -->
  <svg class="icon"><use href="#i-dashboard"/></svg>
  ```
  ```css
  .icon { width: 20px; height: 20px; fill: none; stroke: currentColor; stroke-width: 1.75;
          stroke-linecap: round; stroke-linejoin: round; flex-shrink: 0; }
  ```
- **Icônes disponibles** : Dashboard, Users, UserCheck, Layers, Book, Edit, Attendance, Wallet, Sliders, FileText, BarChart, LogOut, Search, Filter, Sort, Chevron (Down/Right/Left/Up), X, Check, CheckCircle, Copy, Plus, More, Trash, Download, Upload, Eye, EyeOff, Printer, Qrcode, Bell, Wifi, WifiOff, Sync, CloudCheck, CloudOff, AlertTriangle, AlertCircle, Info, Moon, Sun, Lock, Mail, Phone, MapPin, IdCard, ArrowLeft, ArrowRight, Calendar, Clock, UserCircle, Grip, Inbox, ServerOff, Building, Globe, Home, Message, ShieldCheck, Key, GraduationCap.
- **S'il manque une icône sur le site** : prendre [Lucide](https://lucide.dev) (même style 24 px au trait, arrondi), régler `stroke-width` à 1.75 pour rester cohérent.

## 8. Composants (classes CSS du prototype)
**Boutons** — `.btn` + variante. Hauteur 38 px, rayon 6, texte 14 Medium, icône + texte espacés de 8.
| Classe | Aspect | Usage |
|---|---|---|
| `.btn--primary` | fond sauge `#2D6A4F`, texte blanc cassé ; survol `#1E4636` | action principale (1 par zone) |
| `.btn--secondary` | fond blanc, bordure `--line-strong` | action secondaire |
| `.btn--ghost` | transparent, texte `--ink-muted` | action tertiaire |
| `.btn--destructive` | fond blanc, texte rouge, survol teinte danger | supprimer, archiver |
| `.btn--sm` / `.btn--icon` | 32 px / carré | barres d'outils |
| `.is-loading` | texte masqué + spinner | pendant l'action |

**Badges** — `.badge` (pastille arrondie avec point coloré) + `--success`, `--warn`, `--danger`, `--info`, `--neutral`, `--honey` : fond teinte + texte couleur.

**Cartes** — `.card` : fond `--surface`, bordure 1 px `--line`, rayon 10, sans ombre. `.stat-card` : libellé, grand chiffre, variation (`is-up` vert, `is-down` rouge).

**Champs** — `.field` > `.field-label` (13 Medium, astérisque rouge si obligatoire) + `.input` / `.select` / `.textarea` (bordure `--line-strong`, rayon 6) + `.field-help` (12, muted) + `.field-error` (12, rouge, avec icône).

**Autres** (application) : avatar, onglets, contrôle segmenté, menu déroulant, donut, mini-courbe, spinner, en-tête de page, états vides / erreur / hors ligne, toasts (340 px), modales.

## 9. Accessibilité (règles à garder sur le site)
- Contraste : texte ≥ 4.5:1 (AA), viser 7:1 ; bordures et éléments non textuels ≥ 3:1 — tous les jetons ci-dessus sont vérifiés.
- **Focus visible** : contour 2 px `--focus-ring` (`#2D6A4F`), décalé de 1–2 px. Ne jamais le supprimer.
- La couleur n'est jamais le seul signal (badge = point + texte, erreur = icône + texte).
- Cibles cliquables ≥ 44 px sur mobile.

## 10. Démarrage rapide pour le site
```css
:root {
  --paper:#FBFAF7; --surface:#FFFFFF; --surface-sunken:#F4F2EC;
  --ink:#12211B; --ink-muted:#5A6B62; --ink-faint:#66756C;
  --line:#E5E2D9; --line-strong:#928869;
  --sage-600:#2D6A4F; --sage-700:#1E4636; --sage-tint:#EAF2ED;
  --honey:#E9C46A; --honey-ink:#5C4415; --honey-tint:#FBF3E0;
  --danger:#9B2C2C; --warn:#8A5A2B; --info:#2B5F8A; --success:#2D6A4F;
  --focus-ring:#2D6A4F;
  --font-ui:"Public Sans", system-ui, sans-serif;
  --radius-control:6px; --radius-card:10px; --radius-float:16px; --radius-pill:999px;
  --ease-standard:cubic-bezier(0.16,1,0.3,1);
}
@media (prefers-color-scheme: dark) {
  :root {
    --paper:#12211B; --surface:#182A22; --surface-sunken:#0E1A15;
    --ink:#FBFAF7; --ink-muted:#9AA8A0; --ink-faint:#7D8C83;
    --line:#2A3B32; --line-strong:#61816F;
    --sage-600:#8FBFA8; --sage-700:#B7DBC7; --sage-tint:#1E332A;
    --honey-ink:#FBF3E0; --honey-tint:#3A2F16;
    --danger:#E29797; --warn:#D8B27C; --info:#8FB4D8; --success:#8FBFA8;
    --focus-ring:#8FBFA8;
  }
}
body { margin:0; font-family:var(--font-ui); color:var(--ink); background:var(--paper);
       font-variant-numeric:tabular-nums; -webkit-font-smoothing:antialiased; }
```
Pour tout le reste (boutons, champs, badges, cartes…), reprendre `PLAN/prototype/design-system.css` tel quel.

## 11. À faire / à éviter
✅ Une seule action primaire par zone · fond blanc cassé, jamais blanc pur pour la page · vert sauge pour l'action, miel en accent rare · espacements en multiples de 4.
❌ Couleurs ou tailles en dur hors jetons · ombres sur les cartes · plusieurs polices · animations qui rebondissent · icônes pleines mélangées aux icônes au trait.
