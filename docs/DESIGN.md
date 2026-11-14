# DESIGN.md

> Document fixe. Rempli le 2026-11-04 à partir des ressources réelles du poste : `src/GenieSoft.Client/GenieSoft.Client/Resources/` (jetons) et `Controls/` (composants).
> Règle : **toujours utiliser un jeton existant** (`{DynamicResource …}` / `{StaticResource …}`), jamais une couleur ou une taille écrite en dur.

## Principes directeurs
- **Clair et aéré** : espacements cohérents entre le haut et le bas de chaque bloc, modales à hauteur maximale avec défilement interne.
- **Honnête** : aucun élément factice. Tout bouton, champ, filtre, compteur ou texte visible est dynamique et fonctionnel, sinon il est retiré. Un bouton désactivé dit pourquoi.
- **Sobre et lisible** : contraste WCAG AA minimum, une seule couleur d'accent (vert sauge), messages en français simple.

## Charte graphique
Thème clair (`Theme.Light.axaml`) ; un thème sombre existe (`Theme.Dark.axaml`) avec les mêmes noms de jetons.

- **Primaire (accent)** : `Sage600Brush` `#2D6A4F` ; foncé `Sage700Brush` `#1E4636` (fond fixe de la sidebar et des écrans de connexion) ; teintes `SageTintBrush` `#EAF2ED`, `SageTintStrongBrush` `#D7E8DE`.
- **Secondaire (mise en avant)** : `HoneyBrush` `#E9C46A`, encre `HoneyInkBrush` `#5C4415`, teinte `HoneyTintBrush` `#FBF3E0`.
- **Succès / Erreur** : succès `SuccessBrush` `#2D6A4F` (teinte `#EAF2ED`) ; erreur `DangerBrush` `#9B2C2C` (teinte `#F7E9E9`) ; avertissement `WarnBrush` `#8A5A2B` ; information `InfoBrush` `#2B5F8A`.
- **Fond / Texte** : fond de page `PaperBrush` `#FBFAF7`, surface `SurfaceBrush` `#FFFFFF`, surface creusée `SurfaceSunkenBrush` `#F4F2EC` ; texte `InkBrush` `#12211B`, secondaire `InkMutedBrush` `#5A6B62`, discret `InkFaintBrush` `#66756C` ; traits `LineBrush` `#E5E2D9`, `LineStrongBrush` `#928869`.
- **Police(s) et tailles** : **Public Sans** (embarquée, `FontUi`). Tailles `TextXs` 12, `TextSm` 13, `TextBase` 14 (corps), `TextMd` 16, `TextLg` 18, `TextXl` 21, `Text2Xl` 26, `Text3Xl` 32, avec interlignages `Leading*` assortis. Graisses Regular, Medium, SemiBold, Bold.
- **Grille / espacements** : échelle de 4 px — `Space1` 4, `Space2` 8, `Space3` 12, `Space4` 16, `Space5` 20, `Space6` 24, `Space8` 32, `Space12` 48, `Space16` 64, `Space24` 96. Rayons : `RadiusControl` 6, `RadiusCard` 10, `RadiusFloat` 16 (modales), `RadiusPill` 999. Hauteurs : contrôle 38 (`ControlH`), petit 32, ligne de tableau 48 (confort) ou 36 (compact), cible tactile 44.

## Composants UI réutilisables
Tous dans `Controls/` (code) et `Resources/Controls/` (styles). Ne jamais en recréer un équivalent.
- **Bouton primaire** : `Button Classes="primary"` — action principale, une seule par zone.
- **Bouton secondaire** : `Classes="secondary"` ; variante discrète `ghost` ; destructif `danger` ; tailles `sm`, bouton icône `ghost icon sm`.
- **Carte** : `StatCard` (indicateur chiffré), conteneurs à `RadiusCard` sur `SurfaceBrush`.
- **Champ de formulaire** : `Field` (libellé, champ, message de validation **à côté du champ**) et `GrilleFormulaire` pour aligner plusieurs champs.
- **Autres** : `PageHeader` / `Breadcrumb` (en-tête et fil d'Ariane), `AppShell` (sidebar + contenu), `Badge`, `Chip`, `Banner` (message de page), `EmptyState` (liste vide), `Skeleton` et `Spinner` (chargement), `LimitState`, `Donut` et `MiniCourbe` (graphiques), `Icon`, `MarqueGenieSchool` (logo), `DocumentJuridique`, `PortalShell` (portails).

## Wireframes des écrans clés

### Écran : Connexion
- Haut : marque GénieSchool sur fond `Sage700`.
- Centre : identifiant, mot de passe (bouton œil), « Rester connecté sur ce poste » (décoché par défaut), bouton Se connecter avec rouet.
- Bas : « Mot de passe oublié » ; message d'erreur clair (identifiants, serveur injoignable, poste bloqué, école suspendue).

### Écran : Coque principale (toutes les pages)
- Haut : en-tête de page (titre, fil d'Ariane, actions de la page).
- Centre : contenu du module (liste paginée, filtres Actifs / Archivés / Tous, recherche, tri, export).
- Gauche : sidebar 248 px (modules selon les droits, recherche, badges).
- Bas de la sidebar : indicateur de synchronisation, badge utilisateur.

### Écran : Notes & bulletins › Saisie
- Haut : choix classe, matière, période, évaluation.
- Centre : tableau élève par élève (note, Absent, état), moyenne de l'évaluation.
- Bas : Enregistrer, puis bouton d'étape (« Soumettre pour validation… », « Valider… » ou « Verrouiller… » selon les droits), désactivé avec sa raison.

### Écran : Bulletin
- Haut : classe, période, modèle de bulletin.
- Centre : aperçu A4 calculé par le moteur unique (colonnes Notes de classe / Composition, moyenne, coefficient, rang, appréciation).
- Bas : Exporter PDF / Word, Imprimer (un élève ou toute la classe), zones de signature et de cachet.

### Écran : Finances
- Haut : onglets Échéanciers, Paiements, Dépenses, Salaires.
- Centre : liste filtrable (statut, classe, période), situation par élève.
- Bas : actions « Assigner des frais », « Enregistrer un paiement » (une, plusieurs ou toutes les échéances), reçu PDF / Word.

## Parcours utilisateur principal
Produire les bulletins d'une période :
1. Paramètres › Académique et Bulletins : période, types d'évaluation (catégorie), coefficients par niveau, modèle de bulletin.
2. Notes : l'enseignant crée l'évaluation, saisit les notes, **soumet**.
3. La direction **valide** l'évaluation.
4. Conseil de classe : décisions et appréciations.
5. Bulletins : aperçu, export PDF/Word, impression de la classe, signature et cachet.

## Responsive / plateformes cibles
- **Desktop d'abord** : Windows (Avalonia Desktop). Fenêtre minimale 860 × 650.
- Les modales ont une hauteur maximale et défilent à l'intérieur ; les grilles de formulaire passent sur une colonne quand la largeur manque.
- Android, iOS et navigateur : projets présents, non livrés.

## Accessibilité minimale
- Contraste WCAG AA minimum (vérifié pour la sidebar : texte `#FBFAF7` sur `#1E4636` = 10,14:1).
- Anneau de focus visible (`FocusRingBrush`) ; navigation au clavier dans les formulaires.
- Corps de texte à 14 px minimum ; cible cliquable de 44 px pour les actions tactiles.
- Animations réduites si le système le demande (`Motion.axaml`).
- Jamais une information portée par la couleur seule : toujours un texte ou une icône avec.

> Référence réutilisable (site web, jetons CSS, icônes) : [`design-system.md`](../design-system.md) à la racine.
