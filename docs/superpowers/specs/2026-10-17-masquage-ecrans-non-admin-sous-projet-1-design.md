# Masquer les écrans sensibles pour les comptes non-admin — sous-projet 1 (Finances/Utilisateurs/Paramètres)

## Contexte

Pendant la chasse aux bugs de sécurité RBAC du 2026-10-17 (voir les
commits `722c0b6`/`b9b2cfb`/`53ced0d`), l'utilisateur a constaté qu'un
compte avec le rôle Comptable voyait/pouvait faire des choses réservées à
l'Administrateur. La faille technique (contournement RBAC via la synchro
générique) est déjà corrigée. Séparément, l'utilisateur a demandé qu'on
masque aussi certaines **informations** sur l'**interface** pour les
comptes non-admin — pas seulement bloquer des actions (déjà couvert par
`GardeDroits`/RBAC existant), mais cacher des écrans/sections entières
selon le rôle, sur l'ensemble du client. Portée explicitement choisie :
"tout le client" (Élèves/Enseignants/Classes/Matières inclus).

**Cette portée est trop large pour une seule spec.** Découpage en
sous-projets acté avec l'utilisateur, par ordre de sensibilité :

- **Sous-projet 1 (ce document)** : Finances, Utilisateurs, Paramètres —
  les écrans dont la fuite d'information est la plus grave (argent,
  comptes, configuration de l'établissement).
- **Sous-projet 2 (hors périmètre de ce document)** : le reste des
  écrans (Élèves, Enseignants, Classes, Matières, Notes, Présences,
  Stages, Examens, Emploi du temps, Inscriptions, Documents,
  Statistiques, Journal d'audit, Portails, Tableaux de bord). À
  brainstormer séparément une fois le sous-projet 1 livré.

## Constat de départ

Le client n'a aujourd'hui **aucun** mécanisme de masquage par rôle :
`GardeDroits.Autorise(code)` existe déjà et grise des **boutons** selon
une permission (`src/GenieSoft.Client/GenieSoft.Client/Services/GardeDroits.cs`),
mais rien ne filtre jamais la **visibilité des écrans** eux-mêmes — tout
compte connecté voit tout le menu et peut naviguer sur n'importe quel
écran, qu'il ait ou non la permission "Consulter" correspondante (qui
existe déjà dans le catalogue RBAC pour la plupart des entités, mais
n'est vérifiée nulle part côté lecture).

Les permissions "Consulter" déjà accordées à chaque rôle système
(`src/GenieSoft.Persistence.Commun/Configurations/RolePermissionConfiguration.cs`)
expriment déjà, implicitement, à peu près la bonne politique pour ce
sous-projet — le travail consiste à l'appliquer à la navigation, pas à
inventer de nouvelles règles depuis zéro.

## Décisions actées avec l'utilisateur

1. **Granularité** : masquage à l'échelle d'écrans/sections entières
   (pas de champ masqué à l'intérieur d'un écran partagé). Une section
   = un item du menu principal (Finances, Utilisateurs) OU un onglet
   interne de Paramètres (Général, Académique, Frais, Sécurité,
   Apparence).
2. **Défense en profondeur** : deux couches, jamais une seule.
   - Le menu (barre latérale `AppShell`, nav interne de Paramètres)
     cache l'entrée si le rôle n'a pas la permission.
   - Le ViewModel de l'écran refuse aussi de charger les données si la
     permission manque — protège contre un accès direct qui
     contournerait le menu (lien, raccourci, navigation programmatique).
3. **Politique de visibilité pour ce sous-projet** (table de vérité,
   dérivée des permissions déjà accordées dans
   `RolePermissionConfiguration.cs`) :

   | Écran / onglet | Enseignant | Secrétariat | Comptable | VieScolaire | Admin |
   |---|---|---|---|---|---|
   | **Finances** (top-level) | ❌ | ❌ | ✅ | ❌ | ✅ |
   | **Utilisateurs** (top-level) | ❌ | ❌ | ❌ | ❌ | ✅ |
   | Paramètres ▸ Général (identité établissement) | ❌ | ❌ | ❌ | ❌ | ✅ |
   | Paramètres ▸ Académique | ❌ | ✅ | ❌ | ❌ | ✅ |
   | Paramètres ▸ Frais | ❌ | ❌ | ✅ | ❌ | ✅ |
   | Paramètres ▸ Sécurité (comptes/postes/journal d'audit) | ❌ | ❌ | ❌ | ❌ | ✅ |
   | Paramètres ▸ Apparence | ✅ | ✅ | ✅ | ✅ | ✅ |

   Cas particulier **Paramètres ▸ Académique** : Secrétariat possède déjà
   `AnneeScolaireConsulter`/`PeriodeNotationConsulter` (lecture) mais
   aucune permission de création/modification sur ces entités — rendre
   l'onglet visible pour ce rôle lui donne donc naturellement un accès
   **lecture seule** : les boutons Créer/Modifier restent grisés par les
   contrôles `GardeDroits` déjà en place. Aucune nouvelle permission à
   créer en base.
4. **Onglet par défaut masqué** : si l'onglet par défaut de Paramètres
   (`"general"`) est masqué pour le rôle connecté, l'écran redirige vers
   le premier onglet visible plutôt que d'afficher un onglet vide (ex. :
   un Secrétariat ouvrant Paramètres atterrit directement sur
   Académique).
5. **Accès direct bloqué** : état vide avec un message uniforme (même
   famille que `GardeDroits.MessageRefus`, ex. « Vous n'avez pas le droit
   de consulter cet écran. Demandez à un administrateur de le faire. »)
   plutôt qu'une exception non gérée.

## Architecture

**Nouveau helper, dans `GardeDroits.cs`** (même fichier, même esprit que
`Autorise` existant — pas un nouveau concept) :

```csharp
/// <summary>Vrai si l'action/l'écran est accessible : soit aucune session n'est ouverte,
/// soit l'utilisateur connecté possède AU MOINS UNE des permissions données. Sert à la
/// visibilité d'un écran/onglet entier (plusieurs permissions "Consulter" peuvent
/// légitimer l'accès au même écran), contrairement à Autorise qui teste UN seul code
/// pour UNE action précise.</summary>
public static bool AutoriseUnDe(params string[] codes) =>
    !SessionUtilisateur.EstConnecte || codes.Any(SessionUtilisateur.APermission);
```

**Couche menu — `AppShell` (barre latérale)** : chaque bouton de nav
concerné (`Finances`, `Utilisateurs`) reçoit une propriété `IsVisible`
liée à `GardeDroits.AutoriseUnDe(...)` avec le ou les codes de permission
"Consulter" pertinents. `Paramètres` reste toujours visible (c'est
l'écran lui-même qui filtre ses onglets internes — un rôle avec accès à
au moins un onglet doit pouvoir cliquer sur "Paramètres").

**Couche menu — `ParametresViewModel`** : les 5 propriétés
`OngletEst*` existantes (déjà utilisées pour piloter l'`IsVisible` des 5
panneaux) sont doublées de 5 propriétés `OngletVisible*` (une par onglet)
pilotant la visibilité du BOUTON de nav interne correspondant. Le
constructeur (ou l'initialisation de session) choisit `OngletCle` en
fonction du premier onglet visible pour le rôle connecté, au lieu du
`"general"` fixe actuel.

**Couche garde-fou — chaque ViewModel concerné** :
`FinancesViewModel` ; les trois ViewModels de l'écran Utilisateurs
(`UtilisateursListeViewModel`, `UtilisateursFicheViewModel`,
`UtilisateursNouveauViewModel` — la garde protège aussi un accès direct à
la fiche/au formulaire, pas seulement à la liste) ; et les 4 ViewModels de
section Paramètres concernés (`ParametresGeneralViewModel`,
`ParametresAcademiqueViewModel`, `ParametresFraisViewModel`,
`ParametresSecuriteViewModel` — `ParametresApparenceViewModel` n'a besoin
d'aucune garde, ouvert à tous). La méthode de chargement initial de
chacun vérifie `GardeDroits.AutoriseUnDe(...)` en tout premier ; si faux,
pose l'état "accès refusé" au lieu d'appeler le service de données —
réutilise le champ d'erreur déjà existant sur le ViewModel s'il y en a
un, sinon en ajoute un dédié. La vue affiche ce message au lieu de la
liste/formulaire habituel.

## Erreurs et cas limites

- **Un rôle sans AUCUNE permission "Consulter" de ce sous-projet**
  (Enseignant, VieScolaire) : ne voit ni Finances ni Utilisateurs dans le
  menu ; dans Paramètres, ne voit que l'onglet Apparence — c'est le seul
  onglet par défaut pour ces rôles.
- **Session non ouverte** (tests, amorçage) : `AutoriseUnDe` renvoie vrai
  comme `Autorise` — cohérent avec le reste du fichier, ne change aucun
  test existant qui tourne sans session.
- **Administrateur** : voit tout, aucune régression — `Administrateur`
  possède déjà toutes les permissions "Consulter" en base.

## Tests

Même schéma que les tests RBAC déjà existants dans ce projet
(`ServicesSecuriteTests`, `PousserChangementsHandlerTests`) :

- Tests unitaires sur `GardeDroits.AutoriseUnDe` (plusieurs codes, aucune
  session, permission absente/présente).
- Un test par (rôle × écran concerné) confirmant la visibilité attendue
  du bouton de nav — probablement dans un nouveau
  `AppShellVisibiliteTests.cs` et `ParametresViewModelVisibiliteTests.cs`.
- Un test par ViewModel concerné confirmant que le chargement est bloqué
  (état "accès refusé", aucun appel au service de données) quand la
  permission manque, et fonctionne normalement sinon.

## Hors périmètre de ce sous-projet

- Tout masquage sur Élèves/Enseignants/Classes/Matières/Notes/
  Présences/Stages/Examens/Emploi du temps/Inscriptions/Documents/
  Statistiques/Journal d'audit/Portails/Tableaux de bord — sous-projet 2,
  spec séparée.
- Masquage de champs À L'INTÉRIEUR d'un écran partagé (ex. cacher le
  salaire d'un enseignant à un collègue dans une fiche par ailleurs
  visible) — explicitement exclu par la décision 1 (granularité écran
  entier, pas champ).
- Nouvelles permissions en base : aucune de ce sous-projet n'en nécessite
  (la table de décision 3 n'utilise que des permissions déjà seedées).
