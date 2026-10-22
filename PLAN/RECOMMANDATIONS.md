# RECOMMANDATIONS — Refonte & correction (Phase 1 : audit, SANS code)

> **Statut global : en attente de validation, rien implémenté.**
> Ce document est le livrable de la **Phase 1** décrite dans `PROMPT_Gestion_Scolaire.md`.
> Aucune ligne de code n'est écrite tant que l'utilisateur n'a pas répondu **« VALIDÉ »**.
> Rédigé par l'« équipe pluridisciplinaire » : chaque point suit le format §5.2 du PROMPT.

**Date de début d'audit :** 2026-10-18
**Stack détectée :** .NET 10 · Avalonia (Desktop/Android/Browser/iOS) · EF Core + SQLite (local) / PostgreSQL (serveur) · MediatR (CQRS) · xUnit · architecture Clean (Domain → Application → Infrastructure/Persistence.Commun → Api → Client) · hors-ligne d'abord (base locale chiffrée SQLCipher, synchronisation en arrière-plan, Outbox + quarantaine).

**Bulletins exemples :** lus et analysés (`PLAN/Bulletin/Bulletin1.jpg`, `Bulletin2.jpg`). Voir Point 2.

---

## Suivi d'avancement de l'audit (Phase 1)

| Point | Sujet | Statut audit |
|---|---|---|
| 1 | Paramètres — deux types de période | ✅ Rédigé |
| 2 | Notes & Bulletins | ✅ Rédigé |
| 3 | Utilisateurs & rôles (bug connexion + matrice) | ✅ Rédigé |
| 4 | Synchronisation — quarantaine (>80 anomalies) | ✅ Rédigé |
| 5 | Élèves (archivage, import, bandeau) | ✅ Rédigé |
| 6 | Enseignants (modale trop grande) | ✅ Rédigé |
| 7 | Classes (fiche, multi-matières, modif, duplication, archivage) | ✅ Rédigé |
| 8 | Emploi du temps (dates/dispo, historique, dup, export) | ✅ Rédigé |
| 9 | Stages (archives, statut) | ✅ Rédigé |
| 10 | Matières (archiver, fiche) | ✅ Rédigé |
| 11 | Présences (motif de justification) | ✅ Rédigé |
| 12 | Examens (retour arrière, ajout classe, détection auto) | ✅ Rédigé |
| 13 | Finance (assignation, traçabilité, rappels) | ✅ Rédigé |
| 14 | Documents (audit, DOCX/PDF, reçu, attestation) | ✅ Rédigé |
| — | Mécanismes transverses (§4.6) | ✅ Rédigé |
| — | Ordre d'implémentation justifié | ✅ Rédigé |
| — | Questions factuelles | ✅ Rédigé |

---

## Point 1 — Paramètres : les deux types de période

### 1. Compréhension
Il existe deux notions de « période » dans *Paramètres* : l'une dans **Académique**, l'autre dans **Frais de scolarité**. Il faut expliquer leur différence, leur rôle, leurs particularités, et dire si la séparation est claire pour l'utilisateur (impact sur les Bulletins — Point 2 — et la Finance — Point 13).

### 2. État actuel (constaté dans le code)
Ce sont **deux entités de nature fondamentalement différente**, qui ne partagent que le mot « période » :

**`PeriodeNotation`** — `src/GenieSoft.Domain/Entities/PeriodeNotation.cs`
- Intervalle **temporel daté** : `DateDebut`, `DateFin` (bornés, `DateFin > DateDebut`).
- Rattachée à une **année scolaire** (`AnneeScolaireId` obligatoire).
- Propre à l'établissement et **synchronisable** (`EntiteEtablissement` → `EntitesSynchronisables`).
- Drapeaux de cycle de vie : `Cloturee`, `EnCours` ; `EstEnCoursLe(jour)` calcule l'activité à partir des dates (cf. commentaire du code renvoyant à RAPPORT.md §96 : le drapeau `EnCours` n'était positionné par aucun code, d'où « Aucune période active » en permanence — déjà corrigé en calcul dérivé).
- CRUD complet : `PeriodesNotation/Commands/{Creer,Modifier,Archiver}` + `Queries/ObtenirPeriodesNotation`.
- **Rôle** : découpage **pédagogique** de l'année (Semestre 1/2, Trimestre 1/2/3). Les évaluations sont datées dans une période (`CreerEvaluationHandler` vérifie la date dans la période) ; un bulletin est généré **par période** (`GenererBulletinsHandler`, `SynthesePeriodeEleve`).

**`PeriodeFrais`** — `src/GenieSoft.Domain/Entities/PeriodeFrais.cs`
- Simple **étiquette de catalogue** : `Code` + `Libelle`. **Aucune date, aucune année.**
- Hybride : soit **Système** (`Systeme = true`, fournie par GénieSoft, non renommable), soit **personnalisée** (rattachée à un `EtablissementId`). `IEntiteHybrideEtablissement`.
- `Renommer()` interdit sur les périodes système.
- **Rôle** : catégoriser les frais (ex. *Inscription*, *Tranche 1*, *Mensualité*). La **date d'échéance réelle n'est pas ici** : elle vit sur l'`Echeancier` par élève (`src/GenieSoft.Domain/Entities/Echeancier.cs` : `PeriodeFraisId` FK **+** `Echeance` date nullable + `StatutEcheancier`).

**Synthèse de la différence (prouvée par le code) :**

| Critère | `PeriodeNotation` (Académique) | `PeriodeFrais` (Frais) |
|---|---|---|
| Nature | Intervalle **daté** | **Étiquette** (code + libellé) |
| Dates | `DateDebut`/`DateFin` | Aucune (date sur l'échéancier) |
| Année scolaire | Obligatoire | Aucune |
| Portée | Par établissement, **synchronisée** | Système **ou** par établissement (hybride) |
| Cycle de vie | `Cloturee`, `EnCours`, archivable | Renommable (si non système) |
| Usage | Évaluations, synthèses, **Bulletins** | **Échéanciers**, assignation de frais, paiements |

### 3. Inventaire des éléments non dynamiques / non fonctionnels
Sans objet pour un point conceptuel. (Le détail des écrans *Paramètres > Académique* et *Paramètres > Frais de scolarité* a déjà été audité et câblé — RAPPORT.md §96/§97 et §100/§101 ; à revérifier au titre du Point 13 pour la Finance.)

### 4. Cause racine
Pas un bug : **collision de vocabulaire**. Deux concepts sans rapport portent le même nom « période », ce qui laisse croire à l'utilisateur qu'ils sont liés, voire interchangeables, alors qu'ils vivent dans deux sous-systèmes étanches (pédagogie vs. facturation).

### 5. Avis sur la proposition de l'utilisateur
L'utilisateur ne propose pas de solution ; il demande un avis. **Verdict de l'équipe : la séparation technique est correcte et doit être conservée** (fusionner les deux serait une erreur d'architecture : une période de frais n'a pas de dates ni d'année, une période de notation si). **En revanche, la séparation n'est pas assez claire à l'écran** à cause du mot partagé.

### 6. Recommandation finale
**Garder deux entités, lever l'ambiguïté par le vocabulaire et l'aide contextuelle** — aucun changement de modèle de données lourd :

1. **Renommer à l'affichage** (libellés UI uniquement, pas les tables) :
   - Académique → **« Périodes pédagogiques »** (ou « Périodes scolaires »), sous-titre : *« Découpage de l'année en semestres/trimestres. Sert aux notes et aux bulletins. »*
   - Frais → **« Rythmes de paiement »** (ou « Échéances-types »), sous-titre : *« Catégories de frais (inscription, tranches…). La date limite se fixe à l'assignation. »*
2. **Bandeau d'aide** court en haut de chaque onglet rappelant le rôle, pour couper court à la confusion.
3. **Ne jamais présenter les deux listes au même endroit** ni dans un même sélecteur.

Maquette textuelle :
```
Paramètres ▸ Académique                      Paramètres ▸ Frais de scolarité
┌───────────────────────────────┐            ┌───────────────────────────────┐
│ Périodes pédagogiques         │            │ Rythmes de paiement           │
│ Découpage de l'année (notes & │            │ Catégories de frais. La date  │
│ bulletins).                   │            │ limite se fixe à l'assignation│
│  • Semestre 1  01/10 → 31/01  │            │  • Inscription      (système) │
│  • Semestre 2  01/02 → 30/06  │            │  • Tranche 1        (système) │
│  [+ Nouvelle période]         │            │  • Mensualité janv. (école)   │
└───────────────────────────────┘            └───────────────────────────────┘
```

### 7. Impacts techniques
- **Aucune migration**, aucun changement de modèle ni de synchronisation (uniquement des libellés et textes d'aide côté `Client`, dans les vues/VM de Paramètres).
- Fichiers probables : vues/VM *Paramètres > Académique* et *Paramètres > Frais de scolarité* (à confirmer au Point 13).
- Pas d'impact rôles/permissions.

### 8. Plan de tests
- Pas de logique nouvelle → pas de test unitaire supplémentaire indispensable.
- Vérification manuelle UI : les deux onglets affichent les nouveaux intitulés + bandeaux ; rendu sur plusieurs tailles d'écran.
- Non-régression : la suite existante (`PeriodesNotation*`, Finance) doit rester verte.

### 9. Complexité et risques
- **Complexité : très faible.** **Risque : quasi nul** (cosmétique).
- Bénéfice UX élevé : supprime une confusion structurelle qui rejaillit sur les Points 2 et 13.
- Dépendance : à figer **avant** la refonte Bulletins (Point 2) et Finance (Point 13) pour garder un vocabulaire cohérent partout.

---

## Point 2 — Notes & Bulletins (onglet « Bulletin »)

> **Mise à jour du 2026-10-21** : audit exhaustif et recommandation approfondis dans `RAPPORT.md` §114 (en attente de validation, rien implémenté). Une fois validé, le §114 remplace les sections 6.A à 6.E ci-dessous et le découpage en lots de la section 9.

### 1. Compréhension
Auditer l'onglet *Bulletin* (inventaire exhaustif du non-dynamique), analyser les 2 bulletins exemples pour en déduire un bulletin **adaptable à tout type d'école** avec **calculs automatiques**, réorganiser/moderniser la gestion et la saisie, permettre de **privilégier / annuler / sélectionner** des notes (tracé), et produire un bulletin **beau, imprimable, signable** (logo, zones de signature + cachet).

### 2. État actuel (constaté dans le code)
**Chaîne backend (solide) :**
- `SynthesePeriodeEleve` agrège les notes par période (`MoyennesMatieres` en JSON, `MoyenneGenerale`, `Rang`, `EffectifClasse`) — `GenererSynthesesPeriodeHandler`.
- `BulletinCalculateur` calcule, par matière, `MoyenneEleve`, `MoyenneClasse`, `RangMatiere`, + la moyenne générale de classe + une **appréciation auto** (seuils francophones « posés comme défaut d'équipe », cf. commentaire du code : *aucune règle officielle n'existe*).
- `GenererBulletinsHandler` : exige des synthèses, choisit un **gabarit par défaut** (`GabaritBulletin`), gère **versions** + **statuts** (`Genere`/`Publie`/`Corrige`), coefficients lus depuis `CoefficientMatiere` (par niveau × année), enseignant via `AffectationEnseignant`.
- Entités de présentation : `Bulletin`, `LigneBulletin` (NomMatiere, Coefficient, NomEnseignant, MoyenneEleve, **MoyenneClasse**, **RangMatiere**, Appreciation), `SyntheseBulletin` (MoyenneGenerale, MoyenneClasseGenerale, Rang, Effectif, CommentaireDirection).
- `GabaritBulletin` **existe** : `EnteteHtml`, `PiedPageHtml`, `ConfigurationMisePage` (JSON), `ParDefaut`, `Systeme`/établissement, `ValidationAvantPublication`.

**Rendu client (`BulletinView.axaml` + `BulletinViewModel`) — c'est là que ça coince :**
- Rendu **XAML figé**, modèle à **colonne unique** : `Matière · Coeff · Note (/20) · Points (= note×coeff) · Appréciation`, puis totaux (coeff, points), **Moyenne générale /20**, **Rang (Ne/effectif)**, **Mention auto**, remarque (seulement si `CommentaireDirection` renseigné). Bouton **Publier**.
- **Le gabarit n'est PAS utilisé par le rendu** : `GabaritBulletin` pilote la génération mais `BulletinView` ignore `EnteteHtml`/`PiedPageHtml`/`ConfigurationMisePage`. → l'« adaptation à tout type d'école » n'existe pas au rendu.
- **`MoyenneClasse` et `RangMatiere` par matière sont calculés et stockés mais PAS affichés** dans la vue (la colonne montre l'appréciation, pas le rang/la moyenne de classe par matière).

**Onglet *Bulletins* (dans `NotesView.axaml`) :** sélecteur de période + tableau « génération par classe » avec boutons **« Voir »** (ouvre la modale liste `ClasseBulletinsApercuViewModel`) et **« Générer »** (désactivé hors ligne). C'est tout.

### 3. Inventaire exhaustif du non-dynamique / manquant (onglet Bulletin + rendu)
| Élément | Emplacement | Problème | Action |
|---|---|---|---|
| **Impression** | `BulletinViewModel` (retiré volontairement) | Aucune capacité PDF/impression ; le directeur ne peut pas imprimer pour signer | **Brancher** (génération PDF, cf. §4.6 & Point 14) |
| **Export PDF / DOCX** | absent | Exigé (§4.6) | **Brancher** |
| **Logo de l'école** | rendu bulletin | `PreparateurLogo` existe (utilisé par Reçu/Certificat) mais **pas** par le bulletin | **Brancher** |
| **Zones de signature (directeur + enseignants)** | rendu | Inexistantes | **Ajouter** |
| **Emplacement du cachet** | rendu | Inexistant | **Ajouter** |
| **Bloc Décision (Admis/Refusé)** | modèle + rendu | Absent (présent dans les 2 exemples) | **Ajouter** |
| **Blocs Conduite / Travail / Assiduité / Tableau d'honneur** | modèle + rendu | Absents (Bulletin 1 & 2) | **Ajouter (selon gabarit)** |
| **Colonnes Moyenne de classe & Rang par matière** | `BulletinView` | Données présentes, **non affichées** | **Afficher (selon gabarit)** |
| **Split Devoir / Composition** | modèle de note | Une seule moyenne/matière ; Bulletin 1 distingue *moy. de classe* vs *notes de compo* | **Décision de modèle (voir reco 6)** |
| **Moy-annuelle = (MS1+MS2)/2** | calcul | Non calculée au niveau bulletin | **Ajouter (gabarit pro)** |
| **Privilégier / Annuler / Sélectionner des notes** | génération | Inexistant (la synthèse agrège tout) | **Concevoir + tracer** |
| **Adaptation « tout type d'école »** | rendu | Gabarit ignoré au rendu | **Rendre le rendu piloté par gabarit** |

### 4. Cause racine
Pas un bug unique : **dette de conception**. Le socle (gabarit, calculateur, versions/statuts) est bon mais (a) le **rendu** est codé en dur et ignore le gabarit ; (b) le **modèle de note** est mono-colonne alors que les écoles réelles ont des structures différentes (devoir/compo, rang, décision, conduite) ; (c) **aucune capacité d'impression/PDF** n'a jamais été ajoutée.

### 5. Analyse des 2 bulletins exemples (2.2)
**Bulletin 1 — collège général (Rép. Niger / CES Ibil, 2021-2022)**
- En-tête administratif à plusieurs lignes (République, DREN, DDEN, IESG, établissement).
- Colonnes : `Disciplines · Coeff · Moyenne de classe · Notes de compo · Moyenne générale · Rang · Appréciation`.
- Calcul par matière : moyenne générale combine moy. de classe et note de compo ; **rang par matière** + **rang global** (ex. 28e/70).
- Blocs : Conduite (Bien/Passable/Mal/Avert./Blâme), Tableau d'honneur, Travail, Assiduité/retard, Observations (Passe/Redouble), Appréciation du chef d'établissement, Visa des parents. Cachet « Le Proviseur ».
- Échelle : moyenne /20 (ex. 10,57/20), mais colonnes saisies sur un total pondéré.

**Bulletin 2 — formation professionnelle (EPP Aigle, Dosso, 2025-2026)**
- En-tête établissement (nom, adresse, tél, e-mail, arrêté d'ouverture), SECTION (BEP1 Comptabilité), PÉRIODE (semestre 2).
- Colonnes : `Matières · Coeff · Moy-Devoir · Notes Coeffs (= Moy-Devoir × Coeff)`.
- Totaux : Σ coeff + Σ points → **moy-semestrielle** (Σpoints/Σcoeff) ; **Moy-annuelle = (MS1+MS2)/2**.
- **Pas de rang.** Appréciations par cases (Conduite / Travail / Décision Admis-Refusé). Cachet + signature du Directeur Général.

**Différences structurantes :**
| | Bulletin 1 (général) | Bulletin 2 (pro) |
|---|---|---|
| Colonnes de notes | moy. classe + compo + moy. générale | moy-devoir + points pondérés |
| Rang | par matière **et** global | aucun |
| Moyenne finale | /20 | moy-semestrielle + (MS1+MS2)/2 |
| Décision | Passe/Redouble | Admis/Refusé |
| Blocs d'appréciation | conduite/honneur/travail/assiduité | conduite/travail/décision |
| Signataire | Proviseur | Directeur Général |

→ **Un seul rendu figé ne peut pas servir les deux.** D'où la nécessité d'un **gabarit paramétrable**.

### 6. Recommandation finale
**A. Rendre le bulletin piloté par un gabarit paramétrable (exploiter `GabaritBulletin`, déjà présent).**
Plutôt que du HTML libre risqué, définir un **schéma de gabarit structuré** (JSON dans `ConfigurationMisePage`) décrivant : colonnes affichées (moy. classe, compo, moy. générale, rang par matière…), présence/absence du rang global, mode de moyenne finale (`/20` simple | `(MS1+MS2)/2` | semestrielle pondérée), blocs d'appréciation (conduite/travail/décision/honneur/assiduité), libellé du signataire, zones signature/cachet, logo oui/non. Livrer **2 gabarits système prêts** : « Général (avec rang) » et « Professionnel (décision Admis/Refusé) », calqués sur les 2 exemples. L'établissement choisit/duplique/ajuste (sans HTML).

**B. Étendre le modèle de note au besoin du split devoir/composition** — en option pilotée par le gabarit (certaines écoles n'ont qu'une moyenne). Recommandation : garder `Note` atomique mais introduire des **catégories d'évaluation** (devoir/composition via `TypeEvaluation`, déjà présent) et laisser le gabarit décider comment les colonnes sont agrégées. Détail à cadrer en impacts.

**C. Choix des notes pris en compte (2.5) — nouveau mécanisme tracé.** À la génération (ou en amont, par évaluation) : pouvoir **exclure/annuler** une note, **privilégier** une évaluation (pondération), **sélectionner** le périmètre d'évaluations retenues. Tout changement journalisé (qui/quoi/quand/avant→après) via le mécanisme d'historique transverse (§4.6) et le `JournalAuditNotes` existant.

**D. Présentation & impression (2.6).** Rendu HTML→PDF (QuestPDF ou rendu HTML) **piloté par le même gabarit**, avec logo (`PreparateurLogo`), **zones de signature** (directeur + enseignants), **emplacement du cachet**, et **impression en lot** d'une classe (« Imprimer tous les bulletins »). Formats **PDF + DOCX** (§4.6, Point 14).

**E. Saisie des notes (2.4).** Déjà fortement refondue (RAPPORT §110). Recommandation : la conserver, l'aligner sur les catégories d'évaluation (B) et brancher le mécanisme de sélection/annulation (C).

Maquette (onglet Bulletins enrichi) :
```
Bulletins ▸ [Période ▼]  [Gabarit: Général (avec rang) ▼]
┌─ Génération par classe ─────────────────────────────────────┐
│ 6ème A   28 élèves   [Voir] [Générer]  [Imprimer tout ⤓PDF] │
│ Term D   31 élèves   [Voir] [Générer]  [Imprimer tout ⤓PDF] │
└──────────────────────────────────────────────────────────────┘
Rendu d'un bulletin : en-tête(logo) · tableau selon gabarit ·
totaux · décision · [signatures: Directeur __  Enseignant __] · [cachet]
```

### 7. Impacts techniques
- **Modèle/migration SQLite** : enrichir `GabaritBulletin` (schéma JSON de mise en page) — pas de nouvelle table si on reste sur `ConfigurationMisePage`. Éventuelles colonnes pour décision/conduite sur `SyntheseBulletin` (Admis/Refusé, mentions conduite). Tout nouvel attribut **doit passer la synchro** (§4.1) + seed des 2 gabarits système.
- **Application** : adapter `BulletinCalculateur`/`GenererBulletinsHandler` au mode de moyenne du gabarit ; mécanisme de sélection/annulation de notes (nouvelles commandes, tracées).
- **Client** : refonte `BulletinView`/`BulletinViewModel` en rendu **data-driven** par gabarit ; génération PDF/DOCX ; impression en lot ; affichage logo/signatures/cachet.
- **Rôles/permissions** : `bulletin.generer`/`publier` existent ; ajouter droits pour « sélectionner/annuler des notes de bulletin » et « imprimer ».
- **Documents** : converge avec Point 14 (DOCX/PDF Bulletin).

### 8. Plan de tests
- **Unitaires** : `BulletinCalculateur` pour chaque mode de moyenne (simple /20, (MS1+MS2)/2, semestrielle pondérée) ; rang par matière/global ; exclusion/annulation d'une note change bien la moyenne ; sérialisation/désérialisation du schéma de gabarit.
- **Intégration** : `GenererBulletinsHandler` avec gabarit « général » et « professionnel » → lignes et synthèses attendues ; traçabilité des sélections/annulations dans `JournalAuditNotes`.
- **E2E** : générer → sélectionner/annuler des notes → régénérer (version++) → publier → exporter PDF/DOCX → imprimer en lot ; rendu logo/signatures/cachet ; les 2 cas d'école produisent un bulletin conforme à l'exemple correspondant.
- **Non-régression** : la suite Notes (§110) reste verte.

### 9. Complexité et risques
- **Complexité : élevée** (le plus gros chantier). Risques : migration + synchro des nouveaux attributs de gabarit/synthèse ; génération PDF/DOCX fidèle multi-plateforme (Avalonia) ; fidélité aux 2 modèles sans sur-paramétrer.
- Dépendances : Point 1 (vocabulaire période), `TypeEvaluation`/`CoefficientMatiere` (Classes/Matières, Points 7/10), capacité documentaire (Point 14).
- Mitigations : livrer par lots — (1) rendu piloté par gabarit + 2 gabarits système, (2) PDF + logo + signatures + impression lot, (3) sélection/annulation tracée, (4) DOCX.

---

## Point 3 — Utilisateurs & rôles

### 3.1 Bug de connexion « identifiants incorrects » après création

**1. Compréhension.** Après création d'un utilisateur, se connecter avec lui affiche « identifiants incorrects ». Trouver la cause racine et corriger.

**2. État actuel (prouvé par le code).**
- **Création = serveur uniquement.** `UtilisateursNouveauViewModel.Creer` → `ServiceUtilisateurs.CreerUtilisateurAsync` → **POST /api/utilisateurs**. Le corps `CreerUtilisateurApiRequest(NomUtilisateur, NomComplet, RoleId, Telephone, Email)` **n'a pas de mot de passe** : le serveur le **génère** (`CreerUtilisateurHandler` → `GenerateurMotDePasse.Generer()`), le hache, pose `DoitChangerMotDePasse = true`, et **renvoie** le mot de passe temporaire. Rien n'est écrit dans la base **locale** à la création.
- **Connexion = serveur d'abord, local en repli.** `ConnexionViewModel.SeConnecter` appelle `ServiceAuthentification` (POST /api/auth/login) ; **bascule sur `ServiceAuthLocale` (base SQLite locale) uniquement** sur `ConnexionReseauIndisponibleException`.
- **Hachage identique des deux côtés** : `Infrastructure.Security.PasswordHasher` et `Client.Data.LocalPasswordHasher` utilisent tous deux `Microsoft.AspNetCore.Identity.PasswordHasher<Utilisateur>` par défaut → un hash serveur est vérifiable en local. **→ la différence d'algorithme est écartée.**
- **Établissement identique** : création (token admin) et connexion (`ConfigurationClient.Actuelle.EtablissementId`, envoyé par les deux chemins) utilisent le même établissement sur un poste mono-établissement. **→ la piste « mauvais établissement » est écartée** en usage normal.
- **Panneau de succès** (`UtilisateursNouveauView.axaml`) : affiche le mot de passe temporaire et le **nom complet** du compte, mais **jamais l'identifiant de connexion** (`Identifiant`, ex. `rabi.idrissa`, auto-généré depuis le nom complet, modifiable). `NomUtilisateurCree` porte en réalité le `NomComplet` (ligne `NomUtilisateurCree = NomComplet`).

**3. Cause racine (deux mécanismes prouvés, selon l'état du réseau).**
- **(A) En ligne — mécanisme le plus probable du « juste après création ».** Le serveur possède bien l'utilisateur ; la connexion échoue donc parce que **l'identifiant saisi ne correspond pas**. L'identifiant réel est un *slug* auto-généré (`rabi.idrissa`) que **le panneau de succès ne rappelle jamais** : l'administrateur, voyant « Rabi Idrissa », tend à se connecter avec le nom complet (ou un identifiant mal retenu) → « identifiants incorrects ». (Ou mot de passe mal recopié, mais le bouton Copier limite ce risque.)
- **(B) Hors ligne.** Le compte n'existe **que sur le serveur** tant qu'une synchronisation ne l'a pas redescendu en base locale. En connexion hors-ligne (repli `ServiceAuthLocale`), la base locale ne le contient pas → « Identifiants invalides ». `Utilisateur`/`UtilisateurRole` sont bien dans `EntitesSynchronisables`, mais **la disponibilité locale dépend du timing/sens de la synchro** (à vérifier : la descente serveur→local des comptes).

**4. Recommandation.**
- **(A)** Dans le panneau de succès, **afficher explicitement l'identifiant de connexion** (`Identifiant`) à côté du mot de passe (« Identifiant : `rabi.idrissa` · Mot de passe : … »), avec copie. Renommer la propriété `NomUtilisateurCree` pour lever l'ambiguïté (elle contient le nom complet). Message clair : « Communiquez CES deux informations ».
- **(B)** Garantir que le compte est **immédiatement utilisable en local** : soit écrire aussi le compte dans la base locale à la création (chemin local-first comme les autres entités), soit forcer une synchro descendante avant de proposer la connexion, et documenter que la 1ʳᵉ connexion d'un nouveau compte nécessite au moins une synchro. Vérifier / corriger la descente serveur→local de `Utilisateur`/`UtilisateurRole`.
- Message d'échec de connexion inchangé (neutre, pas de fuite d'information : correct pour la sécurité).

**5. Impacts techniques.** (A) Client seul (vue + VM, aucune migration). (B) Potentiellement le pipeline de synchro (sens descendant des comptes) + éventuel chemin de création local-first → à cadrer après réponse à la question factuelle Q3.

**6. Plan de tests.** Unitaire VM : le panneau expose `Identifiant` après création. Intégration : créer via API puis se connecter en ligne avec l'identifiant exact (succès) ; se connecter hors-ligne avant/après synchro (comportement attendu défini). Non-régression : `ConnexionViewModelTests`, `ServiceAuthLocaleTests`, `ServiceAuthentificationTests`.

**7. Complexité et risques.** (A) faible. (B) moyenne (touche la synchro — zone sensible, §4). **Question factuelle Q3** (voir fin de rapport) : au moment du bug, étais-tu **en ligne ou hors-ligne**, et quel **identifiant exact** as-tu saisi ?

### 3.2 Matrice des autorisations

**1. Compréhension.** Fournir la matrice *rôle × fonctionnalité × action* et vérifier que chaque droit est réellement appliqué en **UI** ET en **logique métier**, signaler tout écart.

**2. État actuel (prouvé).** 5 rôles système (`RoleConfiguration`) : **Administrateur, Enseignant, Secrétariat, Comptable, Vie scolaire**. Le mapping est figé dans `RolePermissionConfiguration` (seed) — ~161 permissions atomiques (`module.action`).

**Matrice synthétique (par module ; C=Consulter, A=Créer/Ajouter, M=Modifier, Ar=Archiver, +=action spéciale) :**

| Module / fonctionnalité | Admin | Enseignant | Secrétariat | Comptable | Vie scolaire |
|---|---|---|---|---|---|
| Utilisateurs / Rôles | C A M Désactiver | — | — | — | — |
| Établissement / Paramètres | C M | — | — | — | — |
| Années, périodes de notation, niveaux, barèmes, coeff. | tout | C | C (partiel) | — | — |
| Élèves | C A M +statut | C | C A M +statut | C | C |
| Inscriptions | C A | C | C A | — | — |
| Tuteurs | C A | — | C A | — | — |
| Classes | C A M | C | C | C | C |
| Matières | C A M Ar | C | — | — | — |
| Affectations enseignants | C A | C | — | — | — |
| Enseignants | C A M Désactiver + docs | — | — | — | — |
| Évaluations | C A M Soumettre **Valider** | C A M **Soumettre** | — | — | — |
| Notes | C A M | C A M | — | — | — |
| Bulletins / gabarits | C **Générer Publier** | C | C | — | — |
| Synthèses période | Générer C | — | — | — | — |
| Présences | C A M Justifier | C A M Justifier | — | — | C A M Justifier |
| Motifs d'absence | C A | C | — | — | C A |
| Autorisations de sortie | C A +statut | C A | C A +statut | — | C A +statut |
| Alertes d'absence | C A +statut | C A | — | — | C A +statut |
| Incidents / sanctions | tout | Incidents C A | — | — | tout |
| Stages | C A M Ar | — | C A M | — | — |
| Examens (sessions) | tout | C + saisir résultat | — | — | — |
| Documents élève / générés | C A | — | C A Supprimer | — | — |
| Frais, périodes de frais, modes paiement | tout | — | — | C A Ar | — |
| Échéanciers | C A M | — | — | C A M | — |
| Paiements / reçus | C A Annuler | — | — | C A +Annuler reçu | — |
| Dépenses / catégories | tout | — | — | C A Ar Annuler | — |
| Grille tarifaire | tout | — | — | C A M Ar | — |
| Synchronisation / appareils / journaux | tout | socle | socle | socle | socle |
| Journal d'audit | C | — | — | — | — |

*(« socle » = `synchronisation.pousser/tirer`, `appareil.consulter/creer`, `journal_synchronisation.*` : accordé aux 4 rôles non-admin depuis 2026-10-17, nécessaire au fonctionnement hors-ligne.)*

**3. Application des droits — vérification (écarts prouvés).**
- **UI** : masquage par `GardeDroits.AutoriseUnDe(...)` + `AccesRefuseMessage` sur les écrans (vu sur `UtilisateursNouveauViewModel`). Bon principe, mais c'est du masquage.
- **API (en ligne) : conforme.** Quasi tous les endpoints mutants portent `[RequierPermission]` (ratio 1:1 sur ~60 contrôleurs). Seules exceptions **légitimes** : `auth/login`, `amorcage`, `appareils-licence`, `etablissements-suspension`, et 1 endpoint « moi » de `UtilisateursController` (changer son propre mot de passe — n'exige qu'une session). **Autorisation serveur solide.**
- **⚠️ Logique métier LOCALE (hors-ligne) : ÉCART MAJEUR.** Seuls **24** services locaux appliquent `GardeDroits`. De nombreux services locaux **mutants** n'en ont **aucun** : `ServiceClassesLocal`, `ServiceMatieresLocal`, `ServiceStagesLocal`, `ServiceEcheanciersLocal`, `ServicePaiementsLocal`, `ServiceRecusLocal`, `ServiceDepensesLocal`, `ServiceCategoriesDepenseLocal`, `ServiceModesPaiementLocal`, `ServiceCreneauxEdtLocal`, `ServiceCoefficientsMatiereLocal`, `ServiceAffectationsEnseignantsLocal`, `ServiceDocumentsEleveLocal`, `ServiceDocumentsGeneresLocal`, `ServiceInscriptionsLocal`, `ServiceBulletinsLocal`… → **en mode hors-ligne, un rôle non autorisé peut écrire dans ces modules** : la seule barrière est le masquage UI (contournable) et une **revalidation de push serveur incomplète** (cf. commentaire `RolePermissionConfiguration` sur `PousserChangementsHandler`). **Violation directe du §4.2** (« autorisations vérifiées dans la logique métier, pas seulement en masquant des boutons »).

**4. Recommandation.**
- **Généraliser `GardeDroits`** à **tous** les services locaux *mutants* (après tri de ceux réellement en lecture seule / plomberie de synchro), une garde par action (créer/modifier/archiver/annuler…), avec le `CodesPermission` correspondant — mécanisme transverse (§4.6).
- **Revalider les permissions côté serveur au push générique** (`PousserChangementsHandler`), par entité et action, pour que la synchro refuse une écriture faite hors-ligne sans droit.
- Publier la **matrice** ci-dessus comme écran de référence (lecture seule) dans *Paramètres > Compte et sécurité* ou *Utilisateurs*.

**5. Impacts techniques.** Client (ajout `GardeDroits` dans ~20–25 services locaux) ; Application/Api (revalidation push). Pas de migration. Tests de droits par service.

**6. Plan de tests.** Unitaires : pour chaque service local mutant, un test « rôle sans droit → refus » (modèle existant `ServicesSecuriteTests`, `ServiceElevesLocalDroitsEtAuditTests`). Intégration : push d'une écriture non autorisée → refus serveur. E2E : chaque rôle ne voit et ne peut faire que son périmètre, **hors-ligne comme en ligne**.

**7. Complexité et risques.** Moyenne-élevée (surface large, zone sécurité + synchro). Risque de régression si une garde est trop stricte (ex. socle synchro). **Prioritaire** (sécurité, §4.2) et transverse → à traiter tôt.

---

## Point 4 — Synchronisation : anomalies en quarantaine (>80)

### 1. Compréhension
À chaque action pendant la synchro, le compteur « anomalies de synchronisation / Quarantaine » augmente (>80 aujourd'hui). Trouver la cause racine, corriger, **traiter les anomalies déjà en quarantaine** sans perte de données, et ajouter des tests de non-régression.

### 2. État actuel (prouvé par le code)
L'écran *Anomalies de synchronisation* a **deux onglets** (`AnomaliesSynchronisationViewModel`) :
- **Quarantaine** = `ChangementSortant` locaux marqués `EnQuarantaine` (changements **sortants rejetés**).
- **Conflits** = `JournalConflit` (conflits de fusion champ-à-champ).

**Chaîne de quarantaine (sortants) :**
- `MoteurSynchronisation.PousserAsync` envoie les changements non envoyés/non quarantainés à `POST /api/sync/push`.
- Le serveur (`PousserChangementsHandler`, protocole v2) traite **chaque changement isolément** et renvoie un statut par ligne : `Applique` / `Fusionne` / **`Conflit`** / **`Rejete`**.
- Côté client : un **`Rejete`** → `ChangementSortant.EnregistrerRejet(motif, MaxTentatives)` (`NbTentatives++`). À **`MaxTentatives = 3`**, la ligne passe `EnQuarantaine = true` avec son **motif**. Un **`Conflit`** ne quarantaine **pas** (il est marqué envoyé).

**Ce qui fait qu'un changement est `Rejete` (le serveur lève une exception dans `TraiterChangementAsync`) :**
1. Table non supportée (`NotSupportedException`).
2. Table **`appareil`** → rejet total (gérée serveur uniquement).
3. Tables **`utilisateur` / `utilisateurrole`** → rejet total (correctif faille RBAC du 2026-10-17 : la gestion des comptes ne passe plus par la synchro générique).
4. **Modification d'un enregistrement introuvable sur le serveur** ou appartenant à un autre établissement → `RessourceReferenceeIntrouvableException` (cascade si la **Création** du même enregistrement a elle-même été rejetée/quarantainée → ses Modifications ultérieures sont rejetées « introuvable »).
5. Toute **règle de domaine / contrainte EF (FK)** violée pendant `CreerEtAppliquer` / `AppliquerChangement` (ex. enfant poussé avant son parent, référence manquante).

### 3. Cause racine
**Prouvé :** le compteur Quarantaine ne grandit que par des changements **sortants rejetés** (jamais par les conflits). Donc **le serveur rejette systématiquement certaines écritures du client**. **La cause *précise* est inscrite dans le `Motif` de chaque ligne quarantainée** (visible dans l'onglet Quarantaine) — c'est une donnée d'exécution que l'audit statique ne peut pas lire. **Question factuelle Q4** : ouvrir l'onglet Quarantaine et me donner le **motif** de 5–10 anomalies + les tables concernées.
**Hypothèses les plus probables (par ordre), étayées par le code :**
- **(H1) Cascade Création rejetée → Modifications « introuvable ».** Si une création échoue (règle/FK), toutes les écritures suivantes sur la même ligne sont rejetées en boucle → le compteur grimpe « à chaque action » sur ces entités.
- **(H2) Entité poussée que le serveur refuse par conception** (`appareil`, `utilisateur`, `utilisateurrole`) : un `ServiceXxxLocal` qui écrit encore localement une de ces tables et la met en Outbox verra **chaque** écriture rejetée. (À relier au §3.2 : des services locaux mutants sans garde.)
- **(H3) Ordre de dépendance / FK** : un enfant poussé avant son parent (gabarit `ObtenirOrdre` incomplet pour une table récente) → FK → rejet répété.
- **(H4) Dérive de schéma serveur** : une table/colonne ajoutée côté client mais pas (ou mal) migrée côté serveur → rejet à l'application.

### 4. Recommandation
1. **Diagnostic d'abord** (Q4) : lire les motifs → classer les 80+ par table + type de motif. Le correctif dépend de la famille dominante (H1–H4).
2. **Correctif de fond** :
   - Empêcher l'**émission en Outbox** de changements voués au rejet (tables `appareil`/`utilisateur`/`utilisateurrole` : aucune écriture locale ne doit les mettre en Outbox — à vérifier/supprimer côté `ServiceXxxLocal`).
   - **Chaîner Création→Modification** : ne pas pousser (ni quarantainer) une Modification tant que la Création de la même ligne n'est pas `Applique` (dépendance sur l'enregistrement, pas seulement sur la table).
   - Compléter `EntitesSynchronisables.ObtenirOrdre` pour toute table récente (ordre FK).
   - Vérifier la **parité de schéma** client/serveur (toute table/colonne synchronisée existe des deux côtés).
3. **Traitement des anomalies existantes (sans perte de données)** — nouvelle capacité sur l'onglet Quarantaine :
   - **Analyser** (motif lisible, déjà là), **Rejouer** (re-tenter un envoi après correctif), **Résoudre** (marquer traité si l'enregistrement est finalement présent/cohérent), **Purger en sécurité** (archiver la ligne Outbox **après** avoir vérifié que la donnée n'est pas perdue — soit déjà présente côté serveur, soit volontairement abandonnée). Jamais de suppression aveugle.
4. **Messages** : l'écran doit expliquer chaque anomalie en clair (pas de trace technique), avec l'action possible (§4.4).

### 5. Impacts techniques
- Client : `MoteurSynchronisation` (dépendance Création→Modification, filtrage des tables interdites à l'Outbox), `ChangementSortant` (actions rejouer/résoudre/purger), `AnomaliesSynchronisationViewModel` (actions + messages).
- Application/Api : éventuel durcissement de `PousserChangementsHandler` (motifs plus explicites par famille).
- `EntitesSynchronisables.ObtenirOrdre` (ordre FK). Pas de migration *a priori* (à confirmer selon H4).

### 6. Plan de tests
- **Unitaires** : un `Rejete` incrémente `NbTentatives` et quarantaine à 3 ; un `Conflit` ne quarantaine pas ; une Modification n'est pas poussée avant que sa Création soit appliquée.
- **Intégration** (`SynchronisationBoutEnBoutTests` existe) : pousser Création+Modification d'une même ligne, parent/enfant dans le désordre, table interdite → comportements attendus ; rejouer une ligne quarantainée après correctif → `Applique`.
- **E2E** : enchaîner des actions hors-ligne puis synchroniser → **aucune nouvelle anomalie** (§7.2) ; traiter les anomalies existantes (rejeu/purge) sans perte.

### 7. Complexité et risques
- **Complexité : élevée** (zone la plus sensible, risque de perte de données si la purge est mal faite). **Criticité : haute** (bloquant transverse → **tout en haut de l'ordre d'implémentation**, avec le Point 3).
- Dépendance forte avec §3.2 (services locaux mutants sans garde qui alimentent peut-être l'Outbox de tables interdites).

---

## Point 5 — Élèves

### 5.1 Archiver / Réactiver un élève
**État actuel (prouvé).** Fonctionnalité **déjà implémentée** (§106) via `ChangementStatutEleve` (partagée liste + fiche) : vérifie le droit `eleve.changer_statut`, archive en basculant vers un **statut inactif** (modale motif : transfert/abandon/exclusion…, `ArchiverEleveViewModel`), réactive via `ChangerStatutAsync` vers un statut actif. Le code **gère proprement les cas d'échec avec message** :
- sans droit → message de refus ;
- **aucun statut inactif configuré** → « …aucun statut inactif n'est configuré. Ajoutez-en un dans Paramètres > Académique > Statuts des élèves. » ;
- aucun statut actif → message équivalent.

**Cause racine probable.** Le code étant correct, « ne fonctionne pas » vient très probablement de **données/config** : **aucun statut inactif** (ou actif) n'est configuré pour l'établissement, ou l'utilisateur n'a pas `eleve.changer_statut`. (Possibilité secondaire : build testé antérieur au §106.) **Question factuelle Q5** : que se passe-t-il exactement — bouton absent, message d'erreur affiché (lequel ?), ou rien ne change dans la liste ?

**Question factuelle Q6 (synchronisation refusée, compte « surveillant »).** Vous avez signalé que la synchronisation est refusée avec le compte que vous appelez « surveillant ». Le code ne connaît que 5 rôles système (Administrateur, Enseignant, Secrétariat, Comptable, **Vie scolaire**) — « surveillant » n'existe comme libellé nulle part dans le code (recherche infructueuse). Pour instruire ce signalement : (a) confirmez-vous qu'il s'agit du rôle **Vie scolaire** ? (b) quel est le **message d'erreur exact** affiché ? (c) étiez-vous **en ligne ou hors ligne** au moment du test ? Sans ces 3 éléments, impossible de distinguer entre un problème de permission « socle » (§3.2 — en principe accordée aux 4 rôles non-admin depuis le 2026-10-17), un problème réseau, ou un nouveau cas non couvert par l'audit du Point 4.

**Recommandation.** (a) **Semer un statut inactif par défaut** (et un actif) à la création de l'établissement, pour que l'archivage ne tombe jamais dans l'impasse ; (b) vérifier le filtre/rafraîchissement de la liste après archivage (la ligne doit basculer de « Actifs » vers « Inactifs ») ; (c) confirmer le droit. **Impacts** : seed (migration légère) + vérif UI. **Tests** : archiver sans statut inactif → message ; avec → bascule + message succès ; réactiver → retour actif. **Complexité : faible.**

### 5.2 Import « énormément d'erreurs partout »
**État actuel (prouvé).** `ImporterElevesViewModel` importe un CSV ligne par ligne (POST /api/eleves), avec rapport par ligne. **Mais** :
- **Séparateur de colonnes codé en dur à `;`** (`AnalyserLigneCsv` ne découpe que sur `';'`). **→ un fichier à séparateur virgule `,` (défaut d'Excel dans beaucoup de locales) est lu comme UN seul champ** : `prénom` = ligne entière, tout le reste vide → « le nom est obligatoire » **sur chaque ligne** = « erreurs partout ». **C'est la cause racine prouvée.**
- **Date stricte `AAAA-MM-JJ` + `CultureInfo.InvariantCulture`** (`DateTime.TryParse(..., InvariantCulture, None)`) → un `15/03/2012` (format courant) échoue **sur chaque ligne**.
- **Encodage forcé UTF-8** (`Encoding.UTF8.GetString`) → un fichier **ANSI/Windows-1252** (fréquent via Excel régional) rend les accents en mojibake (noms/matricules abîmés).
- **En-tête toujours sautée** (1re ligne non vide) → un fichier **sans en-tête** perd silencieusement le 1er élève.
- Ordre de colonnes **fixe** (pas de mapping) ; **sexe** accepté seulement « Féminin »/« Masculin » (sinon null silencieux) ; **CSV uniquement** (pas d'Excel .xlsx).

**Cause racine.** Le fichier « rempli » de l'utilisateur n'est quasi certainement **ni en `;`, ni en `AAAA-MM-JJ`, ni en UTF-8** → rejet massif. L'import est trop rigide par rapport à ce qu'un établissement produit réellement.

**Recommandation (répond directement à « points ou virgules » + « régulariser automatiquement »).**
- **Détection automatique du séparateur de colonnes** par analyse de l'en-tête/des 1res lignes : `;`, `,`, tabulation (choisir celui qui donne le plus de colonnes cohérentes).
- **Détection d'encodage** (BOM UTF-8/16 ; sinon repli Windows-1252) au lieu d'un UTF-8 forcé.
- **Dates tolérantes** : accepter `AAAA-MM-JJ`, `JJ/MM/AAAA`, `JJ-MM-AAAA`, `MM/JJ/AAAA` (heuristique), normaliser en interne.
- **Normalisation du sexe** : M/F, H/F, Homme/Femme, Garçon/Fille, Masculin/Féminin.
- **En-tête détectée** (présente ou non) au lieu de toujours sauter la 1re ligne.
- **Rapport clair + corriger-et-réimporter** : chaque ligne en échec expliquée, et possibilité de ne réimporter que les lignes corrigées (jamais de doublon).
- **(Souhaitable)** import **.xlsx** (le format réel le plus fréquent) — cf. capacité bureautique (Point 14).
- Le « séparateur décimal » (point/virgule) concerne surtout les imports chiffrés (notes/finance) : poser **un utilitaire de parsing commun** (§4.6) réutilisable.

**Impacts.** Client (`ImporterElevesViewModel` : détection séparateur/encodage, parsing dates/sexe, en-tête) ; utilitaire de parsing partagé. Pas de migration. **Tests** : fichiers `;`/`,`/tab, UTF-8/ANSI, dates variées, sans en-tête, sexe en abréviations → tous importés ; lignes vraiment invalides → message précis. **Complexité : moyenne.** **Priorité élevée** (bug bloquant signalé).

### 5.3 Bandeau « élèves archivés récemment »
**État actuel (prouvé).** Bloc présent en haut de la liste (`ElevesListeView.axaml:333-355`, `ElevesListeViewModel.cs:366` + `EleveLigne.cs:61`) : « {N} élève(s) archivé(s) récemment », repliable.
**Recommandation.** **Le retirer** comme demandé (vue + code du bloc `ElevesArchivesRecemment` et son état replié/déplié). La réactivation reste accessible via le filtre *Inactifs*. **Impacts** : suppression de code client, aucune migration. **Tests** : la liste s'affiche sans le bloc ; le filtre Inactifs reste fonctionnel. **Complexité : très faible.**

---

## Point 6 — Enseignants : modale « Modifier enseignant » trop grande

**1. Compréhension.** La modale est trop grande ; la rendre adaptable à tous les écrans ou lui ajouter un défilement interne.

**2. État actuel (prouvé).** L'hôte de modale (`MainView.axaml:46-49`) est un simple `Border` (scrim) + `ContentControl Content="{Binding ModalActif}"` — **aucune contrainte de hauteur ni `ScrollViewer` au niveau de l'hôte**. Chaque modale gère donc sa propre taille. `ModifierEnseignantView.axaml` pose une **largeur fixe** (`Width="ModalWLg"`) et **n'a ni `MaxHeight` ni `ScrollViewer`** interne → sur un écran peu haut, elle déborde (barre d'actions/boutons hors écran). **Même défaut sur plusieurs autres modales** (`ModifierEleveView`, `ModifierClasseView`, `CreneauEdtView`) ; `StageView` est l'exception (elle a `ScrollViewer` + `MaxHeight`).

**3. Cause racine.** Violation du **§4.5** (« Modales avec hauteur maximale et défilement interne ») : ni l'hôte ni la plupart des modales ne bornent la hauteur.

**4. Recommandation (mécanisme transverse, §4.6).** Corriger **à l'hôte** : envelopper `ModalActif` dans un conteneur **`MaxHeight` relatif à la fenêtre** (ex. 90 %) + **`MaxWidth`** + **`ScrollViewer` interne** (barre d'actions épinglée hors défilement). Ainsi **toutes** les modales héritent du comportement, `ModifierEnseignantView` comprise, sans correction individuelle — et on supprime la largeur fixe au profit d'un `MaxWidth` responsive. Garder `StageView` comme référence de structure (en-tête fixe / corps défilant / pied fixe).

**5. Impacts techniques.** Client uniquement (`MainView.axaml` hôte + revue des modales qui imposent une taille fixe). Aucune migration, aucun impact données/synchro/droits.

**6. Plan de tests.** Rendu de la modale à 1366×768, 1024×600 et largeur téléphone : la modale tient à l'écran, le corps défile, les boutons restent visibles. Non-régression visuelle des autres modales.

**7. Complexité et risques.** **Faible.** Risque : régression de mise en page sur des modales déjà correctes → vérifier `StageView` et les petites modales de confirmation (ne pas leur imposer une hauteur excessive). À traiter avec les autres chantiers UI (aération §4.5).

---

## Point 7 — Classes

### 7.1 Fiche classe (« Voir classe »)

**1. Compréhension.** Auditer tous les onglets/boutons de la fiche classe, y compris Archiver/Réactiver, et vérifier l'aération.

**2. État actuel (prouvé).** Contrairement à l'hypothèse du cahier des charges, cette fiche **n'a pas d'onglets** — commentaire de tête explicite : *« PUIS DIRECTEMENT .fiche-columns — PAS d'onglets (brief D2, différence de fond avec ElevesFicheView/EnseignantsFicheView, toutes deux à TabControl) »* (`ClassesFicheView.axaml:7-14`). C'est une page unique en deux colonnes (`Grid ColumnDefinitions="2*,1*"`, `:161`) composée de 6 cartes.

**3. Inventaire exhaustif du non-dynamique**
| Élément | Emplacement | Problème | Action |
|---|---|---|---|
| Bouton retour (flèche) | En-tête `:50-52` | Sans `Command` — commentaire : *« cible classes.html, hors périmètre … inerte »* | Brancher |
| Menu « … » → « Imprimer la liste » | `:123-128` | Sans `Command` | Brancher ou retirer |
| **Menu « … » → « Archiver la classe »** | `:130-135` | **Sans `Command`** (`&lt;Button Classes="dropdown-item danger"&gt;` sans attribut `Command`) | **Brancher (voir 7.5)** |
| **« Réactiver »** | — | **N'existe pas** (0 occurrence dans le fichier) | **Ajouter (voir 7.5)** |
| Carte « Présence aujourd'hui » (stat 8/10, barre 80 %, « 1 absent, 1 retard · 5 septembre 2026 ») | `:358-405` | **Entièrement en dur**, commentaire : *« littéral, UNE seule instance figée sur cet écran »* | Brancher sur le vrai module Présences |
| Bouton « Faire l'appel » | `:403` | Sans `Command`, cible un écran qui n'existe pas encore | Brancher ou retirer |
| Résumé « 20 h de cours par semaine… » (carte Emploi du temps) | `:407-410` | Texte littéral, commentaire : *« résumé démonstratif »* | Calculer depuis les vrais créneaux (Point 8) |
| Carte « Alertes » | `:434-446` | `EmptyState` toujours vide, aucune donnée réelle chargée | Brancher une vraie source d'alertes ou retirer |

Éléments dynamiques confirmés (pour ne pas les re-signaler à tort) : nom/type/cycle/effectif/salle, bouton Modifier, menu « Emploi du temps »/« Voir les élèves », carte Informations générales, carte Matières et enseignants, carte Élèves de la classe, bannière de confirmation.

**Aération autour d'Archiver/Modifier** : le conteneur des 3 boutons d'en-tête a un `Spacing` explicite (`Space2`, `:98`). En revanche, **à l'intérieur du Flyout « … »**, les items (y compris le séparateur avant « Archiver la classe », `:129`) n'ont **aucune marge/espacement explicite propre** dans le XAML — contrairement à toutes les autres cartes du fichier qui posent des marges explicites par convertisseur de ressource (ex. `:32-36`, `:151-156`, `:177-181`).

**4. Cause racine.** Pas un bug technique isolé : des éléments de maquette (« brief D2 ») volontairement laissés inertes en attendant les modules cibles (présences, emploi du temps détaillé) ou une fonctionnalité (archivage) jamais implémentée pour `Classe` (détail en 7.5).

**5. Avis sur la proposition.** Votre proposition — « tout soit dynamique et fonctionnel sur tous les onglets, y compris Archiver et Réactiver » — **est la bonne direction et doit être suivie intégralement**. Aucune réserve : rien dans l'architecture n'empêche de câbler ces éléments (le patron existe déjà pour des entités sœurs comme `NiveauClasse` et `Enseignant`).

**6. Recommandation finale.** Câbler dans l'ordre : (1) Archiver/Réactiver (patron `NiveauClasse`, voir 7.5) ; (2) Présence aujourd'hui → requête réelle sur les présences du jour pour cette classe (Point 11) ; (3) Résumé Emploi du temps → calcul réel depuis `CreneauEdt` (Point 8) ; (4) retirer ou implémenter Imprimer/Faire l'appel selon la disponibilité des modules cibles ; (5) ajouter des marges explicites dans le Flyout « … », cohérentes avec le reste du fichier.

**7. Impacts techniques.** Client uniquement pour le câblage des cartes (Présence, Emploi du temps, Alertes). Pour Archiver/Réactiver : voir impacts du 7.5 (Application + Api + permissions). Aucune migration pour le reste.

**8. Plan de tests.** Unitaires : `ClassesFicheViewModel` affiche les vraies stats de présence/emploi du temps une fois câblé. E2E : ouvrir une fiche classe, vérifier qu'aucun bouton visible n'est inerte (ou qu'il est retiré). Non-régression : `ClassesFicheViewModelTests` existants.

**9. Complexité et risques.** Faible à moyenne selon les cartes (Présence/Emploi du temps nécessitent de vraies requêtes agrégées). Pas de risque de régression sur les parties déjà dynamiques.

---

### 7.2 Créer une classe

**1. Compréhension.** Une classe doit pouvoir avoir plusieurs matières ; il faut une sélection multiple.

**2. État actuel (prouvé).** Le champ « Matière » est une **sélection simple**, pas multiple : `MatiereSelectionnee` est typé `MatiereApiDto?` — un seul objet, pas une collection (`ClassesNouveauViewModel.cs:139-140`), lié à un `ComboBox SelectedItem` (`ClassesNouveauView.axaml:221-222`), pas à une liste de cases à cocher. Plus fondamentalement, **cette « matière » n'est même pas un attribut de la classe** : elle n'existe que comme matière du titulaire/professeur principal, via la création d'une `AffectationEnseignant` (`ClassesNouveauViewModel.cs:343-350`), et elle est facultative. L'entité Domain `Classe` (`src/GenieSoft.Domain/Entities/Classe.cs:7-74`) **ne porte aucune propriété Matière ni collection de matières** — aucune table de liaison directe `ClasseMatiere`. La relation Classe↔Matière↔Enseignant passe exclusivement par l'entité `AffectationEnseignant` (ClasseId, EnseignantId, MatiereId, AnneeScolaireId, ProfesseurPrincipal), qui permet en théorie plusieurs couples matière/enseignant par classe (visible en lecture dans la carte « Matières et enseignants » de la fiche, 7.1) — mais **à la création d'une classe, un seul couple (le titulaire) peut être saisi**, pas une liste.

**3. Inventaire.** Sans objet (problème de conception du formulaire de création, pas d'éléments factices).

**4. Cause racine.** Le formulaire de création de classe a été conçu pour saisir *un* titulaire (prof principal + sa matière), pas pour assigner l'ensemble des matières enseignées dans la classe — ce qui se fait normalement, ailleurs dans l'application, via des `AffectationEnseignant` créées une à une (probablement depuis un autre écran, hors périmètre lu ici). Le besoin exprimé (« une classe a plusieurs matières, il faut une sélection multiple ») n'est donc pas un bug, mais une fonctionnalité de saisie groupée qui n'existe pas encore au moment de la création.

**5. Avis sur la proposition.** Non applicable (pas de proposition de l'utilisateur ici, juste un constat + une attente).

**6. Recommandation finale.** Ajouter au formulaire de création (et à la modification, voir 7.3) une **section « Matières enseignées »** avec sélection multiple (liste de cases à cocher Matière × Enseignant, ou au minimum multi-sélection de matières avec affectation d'enseignant différée), qui crée en une fois plusieurs `AffectationEnseignant` (une par matière choisie). Garder le concept de « professeur principal » comme un **drapeau** sur une de ces affectations plutôt que comme un champ séparé.

Maquette :
```
Nouvelle classe
┌─────────────────────────────────────────┐
│ Nom, Niveau, Effectif, Salle…            │
│ Matières enseignées :                    │
│  [x] Mathématiques   — Enseignant: [▾]   │
│  [x] Français        — Enseignant: [▾]   │
│  [ ] Anglais         — Enseignant: [▾]   │
│  (+ Ajouter une matière)                 │
│ Professeur principal : [▾ parmi ci-dessus]│
└─────────────────────────────────────────┘
```

**7. Impacts techniques.** Application : nouvelle commande de création groupée d'affectations, ou boucle client d'appels à `CreerAffectationEnseignant` existant. Client : refonte du formulaire (multi-sélection). Pas de migration (la table `AffectationEnseignant` supporte déjà le N:N).

**8. Plan de tests.** Unitaire : créer une classe avec 3 matières → 3 `AffectationEnseignant` créées. E2E : la fiche classe affiche bien les 3 matières après création.

**9. Complexité et risques.** Moyenne (refonte UI + enchaînement d'appels/commande groupée). Risque faible (aucune donnée existante à migrer).

---

### 7.3 Modifier une classe — bug « enseignant/matière non pris en compte »

**1. Compréhension.** Reproduire et corriger le bug : changer l'enseignant ou la matière d'une classe n'est pas pris en compte. Ajouter la sélection multiple ici aussi.

**2. État actuel / 4. Cause racine (prouvées par le code).**
- **Nom/Cycle/Capacité/Salle sont bien pris en compte** : `ModifierClasseCommand` (`src/GenieSoft.Application/Classes/Commands/ModifierClasse/ModifierClasseCommand.cs:6-12`) les transporte, le handler appelle `classe.Modifier(...)` (`Classe.cs:63-73`). **Cette partie du bug signalé n'est pas reproductible.**
- **Enseignant/Matière ne font structurellement pas partie de cette commande** : `ModifierClasseCommand` n'a **aucun champ `EnseignantId`/`MatiereId`**, ni le body HTTP `ModifierClasseRequeteApi` (`ClassesController.cs:90`).
- Côté client, changer de titulaire passe par un **canal séparé** : `ModifierClasseViewModel.EnregistrerAsync` (`ModifierClasseViewModel.cs:193-201`) crée une **nouvelle** `AffectationEnseignant` **seulement si** prof+matière diffèrent de l'existant — mais **aucune commande `Modifier`/`Supprimer` n'existe pour `AffectationEnseignant`** (seule `CreerAffectationEnseignant` existe). L'ancienne affectation « professeur principal » n'est donc **jamais désactivée**.
- Au rechargement, `ClassesListeViewModel.ChargerClassesAsync` (`:324-327`) fait `.GroupBy(a => a.ClasseId).ToDictionary(g => g.Key, g => g.First())` sur les affectations `ProfesseurPrincipal=true` — avec **deux** affectations désormais vraies pour la même classe (ancienne + nouvelle), `.First()` renvoie un résultat **dont l'ordre n'est pas garanti** : selon l'ordre de retour de la requête, l'écran peut continuer à afficher l'**ancien** enseignant/matière. C'est la cause racine exacte, documentée par le code lui-même (commentaire de tête `ModifierClasseViewModel.cs:22-30` : *« Limite connue : changer de titulaire crée une nouvelle affectation sans désactiver l'ancienne… »*).
- **Sélection multiple** : absente ici aussi, même limitation qu'en 7.2 (`MatiereSelectionnee` single, `ComboBox SelectedItem`, `ModifierClasseView.axaml:101-102`).

**3. Inventaire.** Le bug touche le mécanisme sous-jacent (affectations), pas un simple champ UI non câblé.

**5. Avis sur la proposition.** Non applicable.

**6. Recommandation finale.** Deux correctifs complémentaires, dans l'ordre :
1. **Correctif minimal du bug** : ajouter une commande `ModifierAffectationEnseignant` (ou `DesactiverAffectationEnseignant` + nouvelle création) qui **désactive/archive explicitement** l'ancienne affectation `ProfesseurPrincipal=true` de la classe avant/en même temps que la création de la nouvelle — élimine la condition « deux affectations vraies en même temps » et rend le rechargement déterministe.
2. **Correctif de fond (aligné sur 7.2)** : remplacer le point unique « titulaire + sa matière » par la même section multi-sélection « Matières enseignées » qu'en création, avec des commandes propres Modifier/Retirer sur `AffectationEnseignant`.

**7. Impacts techniques.** Application : nouvelle(s) commande(s) sur `AffectationEnseignant` (Modifier/Désactiver). Client : `ModifierClasseViewModel`/`ClassesListeViewModel` (retirer le `.First()` fragile). Pas de migration.

**8. Plan de tests.** Unitaire : changer le titulaire d'une classe → une seule affectation `ProfesseurPrincipal=true` subsiste pour cette classe après l'opération, avec les nouvelles valeurs. Test de non-régression reproduisant exactement le bug actuel (créer 2 affectations vraies, vérifier que l'ancien comportement `.First()` pouvait échouer) avant le correctif, puis le test inverse après. E2E : modifier l'enseignant d'une classe deux fois de suite, vérifier que la fiche affiche toujours le dernier choisi.

**9. Complexité et risques.** Moyenne. Risque : données existantes déjà en doublon (affectations `ProfesseurPrincipal=true` multiples pour une même classe) à nettoyer en migration de données (pas de perte, juste désactivation des plus anciennes).

---

### 7.4 « Dupliquer 2025-2026 »

**1. Compréhension.** Le bouton ne fonctionne pas ; vérifier aussi que l'année affichée est calculée dynamiquement.

**2. État actuel / 4. Cause racine (prouvées).** Bouton dans `ClassesListeView.axaml:204-213` (liste des classes, pas la fiche). **Aucun attribut `Command`** sur ce `&lt;Button&gt;` (comparer avec le bouton voisin « Nouvelle classe », `:217`, qui a `Command="{Binding NaviguerVersNouvelleClasseCommand}"`). Ce n'est pas une commande qui échoue silencieusement : **la fonctionnalité n'existe tout simplement pas** dans `ClassesListeViewModel` (0 méthode `Dupliquer*`). Commentaire de tête explicite (`ClassesListeViewModel.cs:58-60`) : *« "Dupliquer 2025-2026" reste délibérément inerte… suppose un système d'années scolaires de premier plan qui n'existe pas encore — chantier futur dédié. »*

**Libellé « 2025-2026 »** : **écrit en dur** dans le XAML (`TextBlock Text="Dupliquer 2025-2026"`, `:211`) — pas de binding à une année scolaire calculée. Il restera affiché « 2025-2026 » même après un changement d'année scolaire réelle.

**3/5.** Sans objet / non applicable.

**6. Recommandation finale.** Implémenter la duplication : nouvelle commande Application `DupliquerStructureAnneeScolaire` (classes + leurs affectations titulaires) de l'année scolaire active vers l'année scolaire suivante (créée ou sélectionnée). Calculer dynamiquement le libellé du bouton à partir de l'année scolaire active (`AnneeScolaireActive.Libelle` → année suivante), jamais en dur.

**7. Impacts techniques.** Application (nouvelle commande + validation anti-doublon), Client (bouton câblé + libellé dynamique), aucune migration.

**8. Plan de tests.** Unitaire : dupliquer une classe vers l'année N+1 → nouvelle classe créée avec mêmes attributs, affectations titulaires recopiées. E2E : le libellé du bouton change si l'année scolaire active change.

**9. Complexité et risques.** Moyenne (dépend d'un « système d'années scolaires » encore incomplet côté Client, signalé par le code lui-même comme un chantier séparé).

---

### 7.5 Archiver une classe

**1. Compréhension.** Rendre fonctionnel l'archivage/réactivation d'une classe.

**2. État actuel / 4. Cause racine (prouvées).** La fonctionnalité est **absente à tous les niveaux**, pas seulement non câblée en UI :
- **Application** : `src/GenieSoft.Application/Classes/Commands/` ne contient que `CreerClasse/` et `ModifierClasse/` — aucune commande Archiver/Réactiver. Le patron existe pourtant déjà pour une entité sœur, `NiveauClasse` (`src/GenieSoft.Application/NiveauxClasses/Commands/ArchiverNiveauClasse/`), jamais dupliqué pour `Classe`.
- **Domain** : `Classe` hérite bien de `EntiteEtablissement`/`EntiteBase`, donc dispose techniquement de `MarquerSupprime`/`Restaurer` (`EntiteBase.cs:19-44`) — mais ces méthodes **ne sont jamais appelées** pour `Classe`.
- **Api** : `ClassesController.cs` n'expose que `GET`/`POST`/`PUT` — aucun `DELETE`/archiver/réactiver.
- **Permissions** : seules 3 permissions seedées pour `classe` (`consulter`, `creer`, `modifier` — `PermissionConfiguration.cs:209,210,305`) ; **`classe.archiver` n'existe pas**, alors que `niveau_classe.archiver` existe bien pour l'entité sœur. Côté client, `CodesPermission.cs:22-24` ne définit même pas de constantes `Classe*`.
- **Client** : aucune commande Archiver/Réactiver dans `ClassesListeViewModel.cs` ; le bouton « Archiver la classe » de la fiche (7.1) est inerte, « Réactiver » n'existe pas.

**6. Recommandation finale.** Répliquer intégralement le patron déjà utilisé pour `NiveauClasse` (et `Enseignant` pour la réactivation) : commande `ArchiverClasse`/`ReactiverClasse` (Application), endpoints `DELETE`/réactivation (Api), permission `classe.archiver` (seed + `CodesPermission.cs`), câblage du bouton existant + ajout d'un bouton « Réactiver » conditionnel (fiche + liste, avec filtre Actifs/Archivés/Tous comme pour Élèves).

**7. Impacts techniques.** Application (nouvelles commandes), Infrastructure/Api (endpoints + permission seed), Client (ViewModels Classes + `CodesPermission.cs`). Migration légère pour la seed de permission (pas de perte de données).

**8. Plan de tests.** Unitaire : `ArchiverClasseHandler`/`ReactiverClasseHandler` (succès, refus sans permission). Intégration : endpoint archiver puis lister avec filtre Actifs/Archivés. E2E : archiver une classe depuis la fiche, la retrouver dans le filtre Archivés, la réactiver.

**9. Complexité et risques.** Faible (patron déjà existant et éprouvé sur `NiveauClasse`/`Enseignant`, à répliquer sans invention).

---

## Point 8 — Emploi du temps

### 8.1 Base temporelle et disponibilités

**1. Compréhension.** Toute création doit se baser sur une période (date début/fin) et vérifier la disponibilité (classe/salle/enseignant) avec un message précis en cas de conflit.

**2. État actuel (prouvé).** `CreneauEdt` (`src/GenieSoft.Domain/Entities/CreneauEdt.cs:6-15`) **n'a pas de `DateDebut`/`DateFin`** : c'est un cours **récurrent hebdomadaire valable toute l'année scolaire** (`JourSemaine`, `HeureDebut`/`HeureFin`, `AnneeScolaireId`) — confirmé par le commentaire de tête d'`EmploiDuTempsViewModel.cs:27-32` : *« aucune notion de semaine calendaire précise — aucune donnée de ce genre n'existe côté serveur aujourd'hui »*.

**Vérification de disponibilité, à deux niveaux incohérents :**
- **Couche Api/Application** (`CreneauEdtValidateur.VerifierAbsenceDeConflit`, `src/GenieSoft.Application/CreneauxEdt/CreneauEdtValidateur.cs:8-34`) : vérifie **Classe et Enseignant**, **jamais la Salle**. Message **générique**, sans jour/heure/créneau concurrent précisés.
- **Couche Client réellement utilisée par l'app Avalonia** (`ServiceCreneauxEdtLocal`, écrit directement en SQLite) : **n'appelle ce validateur à aucun moment** (le client n'invoque jamais `CreerCreneauHandler`/`CreneauEdtValidateur`, réservés à l'Api). La seule vérification côté client (`CreneauEdtViewModel.RecalculerConflit`) est **documentée comme purement informative, jamais bloquante** (commentaire de tête, lignes 27-30) ; elle compare Enseignant et Salle (jamais la Classe), produit un **message précis** (« Cet enseignant a déjà un cours mardi de 8h à 9h. ») mais ce message **n'est jamais relu** dans `EnregistrerAsync()` — rien n'empêche d'enregistrer malgré le conflit affiché.
- **Aucune contrainte base de données** empêchant le chevauchement.

**3/4.** Cause racine : la disponibilité réelle de la classe n'est **jamais vérifiée** (ni Api ni Client), celle de la salle/enseignant est vérifiée mais **uniquement informative** côté Client (le chemin réellement exécuté), et **bloquante mais incomplète** (classe/enseignant seulement, message générique) côté Api (chemin jamais exécuté par l'app). Résultat net pour l'utilisateur : **aucun blocage réel de collision aujourd'hui**.

**6. Recommandation finale.** Rendre le contrôle de `RecalculerConflit` **bloquant** côté Client (seul chemin exécuté), en l'étendant pour couvrir **Classe + Enseignant + Salle**, avec le message précis déjà produit (jour, plage horaire, ressource en conflit) affiché **avant** tout enregistrement, bouton de confirmation désactivé tant qu'un conflit est actif (sauf éventuel override explicite avec justification, tracé). Aligner le validateur Api (pour les clients futurs qui l'utiliseraient réellement) pour couvrir aussi la Salle.

**7. Impacts techniques.** Client : `CreneauEdtViewModel` (bloquer l'enregistrement sur conflit). Application : étendre `CreneauEdtValidateur` à la Salle. Pas de migration.

**8. Plan de tests.** Unitaire : créer un créneau en conflit (classe/salle/enseignant) → refus avec message précis. E2E : tenter de créer 2 créneaux qui se chevauchent sur la même salle → bloqué.

**9. Complexité et risques.** Moyenne. Risque de faux positifs si la granularité 15 min n'est pas respectée dans le comparateur.

### 8.2 Historique

**2. État actuel (prouvé).** Aucune table de versionnement. `CreneauEdt.Modifier(...)` (`CreneauEdt.cs:59-78`) **réaffecte directement** les champs — les anciennes valeurs sont perdues. Il existe un `JournalAudit` générique utilisé par Finances/Utilisateurs/Dépenses, mais **ni `CreerCreneauHandler`, ni `ModifierCreneauHandler`, ni `ServiceCreneauxEdtLocal` n'y écrivent** (confirmé par grep).

**6. Recommandation finale.** Brancher `IJournalAuditRepository` sur la création/modification/archivage de créneaux (même mécanisme transverse que Finances/Utilisateurs, §4.6).

**7. Impacts techniques.** Application (handlers créneaux) + Client (`ServiceCreneauxEdtLocal`). Pas de migration (table `JournalAudit` déjà existante).

**8. Plan de tests.** Unitaire : modifier un créneau → une entrée `JournalAudit` est créée avec anciennes/nouvelles valeurs.

**9. Complexité et risques.** Faible (mécanisme déjà éprouvé ailleurs).

### 8.3 / 8.5 Aération et structure du tableau

**2. État actuel (prouvé).** Contrairement à l'hypothèse initiale, la vue **est déjà un rendu élaboré** : code couleur par matière (4 teintes), marges/espacements explicites (`Space1`/`Space2`/`Space3`), bordures séparant jours/colonnes/gouttière d'heures, blocs à coins arrondis affichant matière/sous-titre/plage horaire. **Rien à corriger ici** — le point potentiellement faible est ailleurs : absence de semaine calendaire (8.1) et absence d'indicateur de conflit directement sur la grille (le conflit n'apparaît que dans la modale d'édition).

**6. Recommandation finale.** Ne pas retravailler l'aération (déjà correcte) ; ajouter plutôt un **indicateur visuel de conflit directement sur les blocs concernés de la grille** (bordure rouge + icône), en complément du blocage de 8.1.

**9. Complexité et risques.** Faible.

### 8.4 Duplication de colonne

**2. État actuel / 4. Cause racine (prouvées).** Fonctionnalité **absente** : aucune commande `DupliquerColonne`/`DupliquerJour` dans `EmploiDuTempsViewModel.cs` ni `CreneauEdtViewModel.cs` (grep sur tous les `RelayCommand` du module). Chaque créneau doit être recréé manuellement jour par jour.

**6. Recommandation finale.** Ajouter une commande « Dupliquer ce jour vers… » sur l'en-tête de chaque colonne (sélection du jour cible), créant une copie de chaque `CreneauEdt` du jour source avec le nouveau `JourSemaine` (en passant par la vérification de disponibilité de 8.1).

**7. Impacts techniques.** Client (nouvelle commande + petit sélecteur de jour cible). Application : réutilise `CreerCreneauCommand` existant en boucle. Pas de migration.

**8. Plan de tests.** Unitaire : dupliquer lundi (3 créneaux) vers mardi → 3 nouveaux créneaux créés avec `JourSemaine=2`, conflits détectés si collision.

**9. Complexité et risques.** Faible à moyenne.

### 8.6 Export — bug « les données sont mélangées »

**2. État actuel / 4. Cause racine (prouvées).** Export CSV uniquement (`EmploiDuTempsViewModel.ConstruireExportCsv`, `:349-399`). Cause racine double :
1. **Granularité incompatible** : les créneaux peuvent être créés par pas de 15 min, mais l'export ne génère **qu'une cellule par heure pleine** (`heure += TimeSpan.FromHours(1)`, `:372`) — si deux créneaux distincts tombent dans la même heure civile, la boucle n'en retient qu'un via `FirstOrDefault`, l'autre disparaît silencieusement.
2. **Absence de tri avant `FirstOrDefault`** : contrairement à l'affichage écran (`ReprojeterGrille`, qui fait `.OrderBy(c => c.HeureDebut)`), la liste utilisée pour l'export n'est **pas triée** — le créneau retenu dans la cellule exportée peut être arbitraire et différer de ce qui est affiché à l'écran, ce qui produit l'impression de données « mélangées ».

**6. Recommandation finale.** Deux corrections combinées : (a) réduire la granularité des cellules d'export au pas réel le plus fin utilisé (15 min) ou, plus simplement, lister **toutes** les matières concurrentes dans une cellule au lieu d'une seule (`string.Join`) ; (b) trier `creneauxPertinents` par `HeureDebut` avant toute sélection, pour un résultat déterministe et cohérent avec l'écran.

**7. Impacts techniques.** Client uniquement (`ConstruireExportCsv`). Aucune migration.

**8. Plan de tests.** Unitaire : exporter un jour avec 2 créneaux qui tombent dans la même heure civile → les deux apparaissent (pas de perte), dans un ordre déterministe reproductible.

**9. Complexité et risques.** Faible. Priorité : signalé comme bug actif, à traiter tôt.

---

## Point 9 — Stages

### 9.1 Archives

**1. Compréhension.** Pas d'option pour voir les stages archivés ni pour les réactiver.

**2. État actuel (prouvé).** Confirmé. `Stage` hérite de `EntiteBase`, qui porte un soft-delete générique avec `MarquerSupprime`/`Restaurer` (`src/GenieSoft.Domain/Common/EntiteBase.cs:18-44`) — `Restaurer` existe même avec un commentaire explicite (*« Annule un archivage… la restauration se synchronise vers les autres postes »*). **Mais rien au-dessus n'exploite ce socle pour Stage** :
- Application : aucun `ReactiverStage*` (seul `ReactiverEtablissement` existe, pour un autre module).
- Api : `StagesController.cs` n'expose que GET/POST/PUT/`DELETE→Archiver` — aucune route de réactivation.
- Client : `IStageRepository.cs` n'expose que `ObtenirStagesAsync`, `CreerStageAsync`, `ModifierStageAsync`, `ArchiverStageAsync`.
- Lecture : `EfStageRepository.cs:17` et `LocalStageRepository.cs:18` filtrent tous deux `.Where(s => ... && !s.EstSupprime)` — **un stage archivé disparaît purement et simplement**, sans paramètre « inclure les archivés ».
- UI : l'enum `FiltreStatutStage` (`StagesListeViewModel.cs:21-28`) ne propose que `Tous, AVenir, EnCours, TerminesSansNote, Evalues` — pas d'option « Archivés ». Aucun bouton « Réactiver » dans `StagesListeView.axaml`.

**3/4.** L'archivage d'un stage est une **suppression logique irréversible en pratique** : le socle technique existe en Domain mais n'est câblé à aucune couche au-dessus.

**6. Recommandation finale.** Répliquer le mécanisme transverse Archiver/Réactiver (§4.6, déjà utilisé pour Élèves) : ajouter un filtre « Archivés »/« Tous » à `FiltreStatutStage`, une commande `ReactiverStage` (Application + Api + Client), en s'appuyant sur `EntiteBase.Restaurer` déjà disponible.

**7. Impacts techniques.** Application (nouvelle commande), Api (endpoint), Client (filtre + bouton). Pas de migration (le socle `EstSupprime`/`Restaurer` existe déjà).

**8. Plan de tests.** Unitaire : archiver puis réactiver un stage → redevient visible dans le filtre « Tous »/« Actifs ». E2E : filtre Archivés affiche bien les stages archivés.

**9. Complexité et risques.** Faible (socle déjà prêt, juste à exposer).

### 9.2 Statut

**1. Compréhension.** Comprendre comment un stage change de statut (automatique ou manuel) et garantir qu'un stage ne soit jamais « Évalué » sans note.

**2. État actuel (prouvé).** **Aucun champ `Statut` stocké** : ni sur `Stage.cs` (Domain), ni comme enum `StatutStage` côté Domain. Le statut est **entièrement calculé côté Client** (`StageLigne.cs:10-16, 88-92`) :
```csharp
public StatutStage Statut =>
    NoteFinale is not null ? StatutStage.Evalue :
    DateTime.Today < DateDebut ? StatutStage.AVenir :
    DateTime.Today > DateFin ? StatutStage.TermineSansNote :
    StatutStage.EnCours;
```
Les 4 statuts demandés (À venir, En cours, Terminé sans note/« à noter », Évalué) existent bien, dérivés des dates et de la présence d'une note. **Passage 100 % automatique** — aucun champ « Statut » dans le formulaire `StageViewModel.cs` (modale Nouveau/Modifier stage), confirmé par absence de toute occurrence de « Statut » dans `StageView.axaml`.

**Règle anti-« Évalué sans note »** : pas une garde métier dédiée, mais une **conséquence structurelle** — `Evalue` est *défini* comme « NoteFinale != null » : il est donc tautologiquement impossible qu'un stage soit « Évalué » sans note. Les seuls contrôles explicites portent sur la valeur de la note (`Stage.cs:114-117` : note négative ou supérieure au barème → `DomainException`), repris côté client (`StageViewModel.ValiderNoteFinale`).

**5. Avis sur la proposition.** Votre proposition — « ajouter un champ Statut dans Nouveau stage et Modifier » — **n'est pas recommandée**. Un champ manuel introduirait un risque de désynchronisation (un utilisateur pourrait positionner « Évalué » sans note, ou laisser « En cours » après la date de fin) que le calcul automatique actuel élimine structurellement. **Le mécanisme actuel est le bon choix et doit être conservé.**

**6. Recommandation finale.** Garder le statut 100 % calculé (pas de champ stocké/saisi). Seule amélioration utile : afficher ce statut calculé directement sur la fiche/liste si ce n'est pas déjà fait de façon visible partout (badge coloré par statut), pour que l'automatisme soit lisible sans ambiguïté par l'utilisateur.

**7. Impacts techniques.** Aucun changement de modèle nécessaire. Éventuel ajustement d'affichage (badge) côté Client uniquement.

**8. Plan de tests.** Unitaire existant/à compléter : `StageLigne.Statut` retourne `Evalue` si et seulement si `NoteFinale != null`, `AVenir`/`TermineSansNote`/`EnCours` corrects selon les dates du jour.

**9. Complexité et risques.** Très faible — confirmation d'un choix de conception déjà correct, pas de correctif nécessaire.

---

## Point 10 — Matières

### 10.1 Archiver

**1. Compréhension.** L'archivage de matière ne fonctionne pas ; il faut pouvoir réactiver.

**2. État actuel (prouvé).** **L'archivage fonctionne réellement, de bout en bout, dans les deux modes** (serveur et hors-ligne) :
- UI → ViewModel : `MatieresListeViewModel.cs:393-409` et `MatieresFicheViewModel.cs:476-492` (`ArchiverAsync`), avec confirmation modale.
- Mode serveur : `ServiceMatieres.cs:72-79` → vrai `HTTP DELETE api/matieres/{id}`.
- Mode local : `ServiceMatieresLocal.cs:48-57` → `matiere.MarquerSupprime(...)` + `SaveChangesAsync` réels.
- Api → Application : `MatieresController.cs` (`DELETE`) → `ArchiverMatiereHandler.cs:20-30` → `MarquerSupprime` + `EnregistrerAsync`.
- Lecture : `EfMatiereRepository.cs:17` filtre `!m.EstSupprime` — la matière disparaît bien de la liste après archivage.

**Ce n'est donc pas un bouton non câblé ni une erreur silencieuse** : « Archiver » est réel.

**Réactivation : absente, par choix de conception explicite, documenté dans le code lui-même** (`MatieresFicheViewModel.cs:471-475`) : *« Contrairement à Enseignant.Desactiver (réversible via "Réactiver"), l'archivage est une suppression logique — la matière disparaît des listes. »* Aucune commande `ReactiverMatiere`, aucune route API, aucune méthode dans `IMatiereRepository.cs`.

**4. Cause racine.** Pas un bug : l'archivage de Matière a été conçu comme **suppression logique définitive**, sans exposer le socle `EntiteBase.Restaurer()` pourtant disponible en Domain — contrairement au module Enseignant qui a son propre mécanisme Actif/Inactif réversible.

**6. Recommandation finale.** Si votre attente (« on doit pouvoir réactiver ») doit être satisfaite, **aligner Matière sur le patron Élèves/Enseignant/Stage (§4.6)** : ajouter `ReactiverMatiere` (Application + Api + Client) et un filtre Actifs/Archivés/Tous dans la liste des matières, en réutilisant `EntiteBase.Restaurer()` déjà disponible — exactement comme pour `NiveauClasse` (Point 7.5) et Stages (9.1).

**7. Impacts techniques.** Application (nouvelle commande), Api (endpoint), Client (filtre + bouton Réactiver). Pas de migration.

**8. Plan de tests.** Unitaire : réactiver une matière archivée → redevient visible et utilisable (affectations, coefficients). E2E : filtre Archivés sur l'écran Matières.

**9. Complexité et risques.** Faible (même patron que 9.1/7.5, déjà éprouvé ailleurs).

### 10.2 Fiche Matière

**1. Compréhension.** Améliorer la fiche pour que tout soit fonctionnel et dynamique, avec inventaire exhaustif.

**2. État actuel (prouvé) — bilan très positif, contrairement à l'hypothèse initiale.** La fiche (`MatieresFicheView.axaml`/`MatieresFicheViewModel.cs`) **n'a pas d'onglets** (commentaire de tête explicite) : en-tête + 2 colonnes de cartes.

**3. Inventaire exhaustif** — vérification carte par carte (voir détail complet remonté par l'exploration de code) :
| Carte / zone | Éléments | Statut |
|---|---|---|
| En-tête | Breadcrumb, retour, avatar, titre, badge Coefficient, sous-titre, boutons Modifier/Archiver, bandeau succès, spinner | **Toutes dynamiques/fonctionnelles** |
| Informations générales | Code, Cycles, Classes, Enseignants assignés | **Dynamiques** (calculées depuis les vraies affectations/coefficients) |
| Coefficients par niveau | Liste réelle, formulaire d'ajout inline (Niveau/Année/Coefficient), bouton « + » | **Dynamiques et fonctionnels** (GET/POST réels) |
| Classes où la matière est enseignée | Liste de chips | **Dynamique** |
| Enseignants assignés | Liste groupée par enseignant réel | **Dynamique** |
| Alertes | Détection réelle « classe affectée sans coefficient configuré pour son niveau/année » | **Dynamique** (contrairement aux cartes « Alertes » figées trouvées sur Classes/Enseignants/Élèves — voir Point 7.1) |

**Aucun élément statique/factice résiduel** n'a été trouvé sur cette fiche. Le commentaire de tête du ViewModel documente lui-même que la fiche **affichait auparavant des données figées pour « Mathématiques »**, corrigé en 2026-09-20 puis complété le 2026-10-05 (RAPPORT.md §54) : l'inventaire confirme que ce chantier est **déjà terminé**.

**6. Recommandation finale.** Rien à corriger sur le contenu fonctionnel de cette fiche — elle est déjà entièrement dynamique. Seule action restante liée à ce point : câbler Archiver/Réactiver (10.1) une fois cette fonctionnalité étendue.

**7. Impacts techniques.** Aucun (hors 10.1).

**8. Plan de tests.** Non-régression : tests existants sur `MatieresFicheViewModel` (coefficients, alertes, affectations).

**9. Complexité et risques.** Nul — ce sous-point ne nécessite aucune action, à l'exception de 10.1.

---

## Point 11 — Présences

### 11.1 Faire l'appel

**1. Compréhension.** Comment saisit-on un motif de justification à l'appel ?

**2. État actuel (prouvé).** **Ça fonctionne déjà, de bout en bout.** Chaque ligne de l'appel (`AppelLigne.cs`) porte `MotifsDisponibles`/`MotifSelectionne` (lignes 36, 42-43) ; côté vue, un `ComboBox` (`PresencesView.axaml:273-288`) apparaît dès qu'une ligne est basculée sur « Absent » (`IsVisible="{Binding EstAbsent}"`). À l'enregistrement, `PresencesViewModel.EnregistrerAppel` (lignes 769-847) transmet `MotifSelectionne?.Id` dans la requête API (`CreerPresenceApiRequest`/`ModifierPresenceApiRequest`), reçue par les Handlers serveur sur la colonne `MotifAbsenceId`. Documenté comme correction du 2026-09-20 dans le commentaire de tête du ViewModel.

**4. Cause racine.** Sans objet — fonctionnalité déjà opérationnelle.

**6. Recommandation finale.** Rien à corriger sur ce sous-point.

**9. Complexité et risques.** Nul.

### 11.2 Registre des absences — bug « justification non enregistrée »

**1. Compréhension.** Reproduire et corriger : la justification saisie sur un statut « non justifié » n'est pas enregistrée dans le Registre.

**2. État actuel / 4. Cause racine (prouvées) — le bug n'est PAS où on l'attendrait.** La commande `JustifierPresence` **existe, est appelée depuis le Registre** (`PresencesViewModel.MarquerJustifiee`/`MarquerSelectionJustifiees`, lignes 851-911 → `_servicePresences.JustifierAsync`), et **persiste correctement en base** : `JustifierPresenceHandler.Handle` met à jour `JustificationStatut`, écrit une ligne `HistoriquePresence`, et fait un vrai `SaveChanges` (même schéma côté client offline, `ServicePresencesLocal.JustifierAsync`). **Deux défauts distincts, pas un câblage manquant :**

1. **Aucun chemin UI pour justifier une ligne déjà étiquetée « Non justifiée »** — exactement le cas demandé. Le menu « Marquer comme justifiée » est conditionné par `IsVisible="{Binding EstEnAttente}"` (`PresencesView.axaml:771`) : pour une ligne « Non justifiée » (`AbsenceLigne.EstDelaiDepasse`), **aucun item de menu ne permet de la justifier** — seul « Voir la fiche élève » reste disponible (documenté explicitement en commentaire XAML, lignes 718-734). De plus, `StatutJustificationApi.NonJustifiee` n'est **jamais réellement écrit en base** : c'est un badge purement calculé côté UI (délai de 7 jours dépassé), pas une valeur persistée — le Handler accepterait pourtant n'importe quelle transition, c'est bien l'UI qui ne la propose jamais.
2. **Rafraîchissement local non synchronisé après succès** — `MarquerJustifiee`/`MarquerSelectionJustifiees` mutent seulement l'objet en mémoire après succès (`ligne.Justification = ...`), **sans jamais rappeler `RafraichirLignesRegistre()`/`AppliquerFiltreRegistre()` ni recharger `_presences` depuis le service** — contrairement à `EnregistrerAppel` qui le fait systématiquement. Conséquence : le cache `_presences` reste périmé, et comme le filtre « Justification : En attente » n'est réappliqué qu'au déclenchement explicite d'un changement de filtre/tri (jamais sur un changement de `AbsenceLigne.Justification`), **la ligne justifiée reste affichée dans la liste « En attente »** — donnant l'impression trompeuse que rien n'a été enregistré, alors que la base est correcte.

**6. Recommandation finale.** Deux correctifs ciblés : (a) ajouter un item de menu « Justifier » **aussi pour les lignes « Non justifiée »** (pas seulement « En attente »), avec le même sélecteur de motif qu'à l'appel ; (b) faire en sorte que `MarquerJustifiee`/`MarquerSelectionJustifiees` rappellent systématiquement le rechargement + `AppliquerFiltreRegistre()` après succès, exactement comme `EnregistrerAppel`.

**7. Impacts techniques.** Client uniquement (`PresencesView.axaml` + `PresencesViewModel.cs`). Aucune migration, aucun changement Application/Api (le Handler fonctionne déjà correctement).

**8. Plan de tests.** Unitaire : `MarquerJustifiee` recharge bien `_presences` et réapplique le filtre après succès (test de régression ciblé sur le bug exact). E2E : justifier une ligne « Non justifiée » depuis le Registre → elle disparaît immédiatement du filtre « En attente »/« Non justifiée » et apparaît comme « Justifiée ».

**9. Complexité et risques.** Faible — correctif ciblé sur un ViewModel, sans toucher au Handler ni au modèle de données.

---

## Point 12 — Examens

### 12.1 Retour en arrière

**1. Compréhension.** Pouvoir revenir à une étape antérieure sans perdre l'historique des étapes non modifiées.

**2. État actuel (prouvé).** Enum `EtapeSessionExamen` : `ListeConstituee, Transmise, Convoques, ResultatsRecus`. Chaque transition (`SessionExamen.Exporter`, `MarquerConvoques`, `MarquerResultatsRecus`) est **strictement unidirectionnelle** : elle lève une `DomainException` si appelée hors ordre, et **aucune méthode inverse n'existe** dans `SessionExamen.cs`. Côté Application, seules 4 commandes existent (`CreerSessionExamen`, `ExporterListeCandidats`, `MarquerCandidatsConvoques`, `EnregistrerResultatCandidat`) — aucune `RevenirEtapePrecedente`/`AnnulerTransmission`/`AnnulerConvocation`. Côté client, le stepper (`Etape1Fait`…`Etape4Fait`) est un **pur indicateur de progression en lecture seule**, sans bouton de retour.

**4. Cause racine.** Pas un bug : fonctionnalité jamais conçue — le cycle de vie a été modélisé comme une progression à sens unique.

**6. Recommandation finale.** Ajouter des commandes inverses explicites (`AnnulerTransmission`, `AnnulerConvocation`) qui **remettent l'étape précédente ET conservent une trace** (horodatage + motif + utilisateur) de l'annulation dans `JournalAudit` (mécanisme transverse §4.6 — qui n'existe pas non plus aujourd'hui pour ce module, voir 12.4), plutôt qu'un simple downgrade silencieux de l'enum. Les résultats déjà saisis (`EnregistrerResultatCandidat`) ne doivent pas être perdus par un retour en arrière sur une étape antérieure (Transmission/Convocation) — à garantir par la conception de la commande inverse (elle ne doit toucher que l'étape, jamais les résultats candidats).

**7. Impacts techniques.** Application (nouvelles commandes inverses + garde de cohérence), Client (boutons de retour sur le stepper), journalisation (12.4). Pas de migration (l'enum existe déjà).

**8. Plan de tests.** Unitaire : revenir de `Convoques` à `Transmise` ne perd pas les candidats ni les données de transmission ; tenter un retour incohérent (ex. depuis `ListeConstituee`) est refusé.

**9. Complexité et risques.** Moyenne (nécessite de bien définir ce qui est préservé/annulé à chaque retour).

### 12.2 Ajout de classe après création

**2. État actuel (prouvé).** Confirmé : `CreerSessionExamenCommand.ClasseIds` est **l'unique point d'entrée** pour fixer les classes concernées, dans une opération transactionnelle unique (`CreerSessionExamenHandler.Handle`). `ISessionExamenRepository`/`ICandidatExamenRepository` n'exposent **aucune méthode d'ajout différé**. Aucune commande `AjouterClasse`/`AjouterCandidat` n'existe dans `src/GenieSoft.Application/SessionsExamen/`. Côté client, une fois `Session` non nulle, seules `ConfirmerExportAsync`/`ConvoquerAsync`/`DefinirResultatAsync` sont proposées.

**4. Cause racine.** Conception initiale : la liste de classes est traitée comme figée dès la création, sans anticiper un ajout a posteriori.

**6. Recommandation finale.** Ajouter une commande `AjouterClasseSessionExamen` (Application + Api + Client), utilisable **tant que la session est encore à l'étape `ListeConstituee`** (avant transmission), qui ajoute les `CandidatExamen` correspondant aux inscriptions actuelles de la classe ajoutée — en cohérence avec 12.3.

**7. Impacts techniques.** Application (nouvelle commande), Api (endpoint), Client (bouton « Ajouter une classe » sur l'écran Session, visible seulement à l'étape `ListeConstituee`). Pas de migration.

**8. Plan de tests.** Unitaire : ajouter une classe à une session en `ListeConstituee` → les élèves inscrits de cette classe apparaissent comme candidats. Refus si la session a déjà été transmise.

**9. Complexité et risques.** Faible à moyenne.

### 12.3 Détection automatique des inscriptions

**2. État actuel (prouvé).** `CandidatExamen` est un **snapshot figé**, documenté explicitement dans le code (*« la classe est capturée à l'inclusion, pas recalculée depuis l'inscription courante »*) : la liste est peuplée **une seule fois**, à `CreerSessionExamenHandler.Handle`, par une requête ponctuelle sur les inscriptions du moment — jamais recalculée ensuite. La lecture (`ObtenirCandidatsSessionHandler`) interroge directement la table `CandidatExamen`, sans jointure avec `Inscription`.

**4. Cause racine.** Conception volontaire (stabilité de la liste si un élève change de classe après coup) qui a pour effet collatéral de **ne jamais détecter une inscription postérieure** — ce qui est précisément le problème signalé.

**6. Recommandation finale.** Combiner avec 12.2 : à l'étape `ListeConstituee` uniquement (avant transmission), détecter automatiquement les nouvelles inscriptions dans les classes déjà concernées par la session (requête de différence Inscriptions actuelles vs. `CandidatExamen` existants) et proposer leur ajout (notification ou ajout automatique avec trace). Une fois la session `Transmise`, revenir au comportement figé actuel (la stabilité reste justifiée après transmission).

**7. Impacts techniques.** Application (requête de détection + éventuelle commande d'ajout automatique), Client (notification/bouton « Nouveaux élèves détectés »). Pas de migration.

**8. Plan de tests.** Unitaire : inscrire un élève dans une classe concernée après création de la session (encore en `ListeConstituee`) → détecté ; après transmission → non détecté (comportement figé volontaire).

**9. Complexité et risques.** Moyenne (dépend de 12.2).

### 12.4 Historique

**2. État actuel (prouvé).** **Aucune journalisation.** `ModulesAudit`/`ActionsAudit` ne contiennent aucune entrée liée aux examens. Aucun des 4 Handlers du module (`CreerSessionExamen`, `ExporterListeCandidats`, `MarquerCandidatsConvoques`, `EnregistrerResultatCandidat`) n'écrit dans `IJournalAuditRepository` (confirmé par grep). Seules traces : les horodatages `DateCreation`/`DateModification` génériques, écrasés à chaque transition — pas un historique consultable par étape.

**6. Recommandation finale.** Brancher `IJournalAuditRepository` sur les 4 Handlers existants + les futures commandes inverses (12.1) et d'ajout de classe (12.2), avec le même mécanisme transverse déjà utilisé pour Finances/Utilisateurs/Dépenses (§4.6) : qui, quoi, quand, ancienne→nouvelle valeur.

**7. Impacts techniques.** Application uniquement (ajout d'appels à `IJournalAuditRepository` dans les Handlers existants). Aucune migration (table déjà existante).

**8. Plan de tests.** Unitaire : chaque transition de `SessionExamen` produit une entrée `JournalAudit` correspondante.

**9. Complexité et risques.** Faible — mécanisme déjà éprouvé ailleurs, simple à répliquer.

---

## Point 13 — Finance

### 13.1 Assigner des frais

**1. Compréhension.** Éviter les répétitions à l'assignation de frais sur plusieurs périodes ; permettre de payer une, plusieurs, ou toutes les échéances en une fois.

**2. État actuel (prouvé).** Modale `AssignerFraisViewModel.cs` : **un seul sélecteur de période à la fois** (`PeriodeSelectionnee`, ligne 129) ; `AssignerAsync()` construit **un seul** `CreerEcheancierApiRequest`. Côté Api, `EcheanciersController.Creer`/`CreerEcheancierCommand` ne prennent qu'**un seul** `PeriodeFraisId` — **aucun endpoint ni commande de création en masse**. Pour assigner un frais sur 3 trimestres, l'utilisateur doit **répéter l'opération manuellement 3 fois**. **Aucun bouton « Période suivante »** (recherche infructueuse dans tout le dépôt). Chaque `Echeancier` a bien sa propre date (`Echeance` nullable, par construction puisqu'il n'y a pas de création groupée), modifiable ensuite via `ModifierEcheancierAsync` tant qu'aucun paiement n'a été enregistré (`Echeancier.Modifier` refuse si `MontantPaye > 0`).

**Paiement** : `EnregistrerPaiementViewModel.cs` — **sélection unique** d'échéancier (`EcheancierSelectionne`, pas de `CheckBox`/multi-sélection). `EnregistrerAsync()` construit un seul `CreerPaiementApiRequest` lié à un seul échéancier, montant borné à son solde. **On ne peut payer qu'une échéance à la fois** — pour en régler plusieurs, il faut rouvrir/valider la modale autant de fois que nécessaire. Aucun mécanisme « tout payer »/sélection multiple de lignes.

**4. Cause racine.** Dette de conception : les deux formulaires (assignation, paiement) ont été conçus pour l'unité (une période, une échéance), sans jamais prévoir d'opération groupée — alors que le modèle de données (`Echeancier` par période, indépendants) le permettrait sans migration.

**6. Recommandation finale.**
- **Assignation multi-périodes** : dans la modale `AssignerFraisViewModel`, remplacer le sélecteur de période unique par une **sélection multiple** (de la 1ʳᵉ à la dernière période, ou cases à cocher), avec une date d'échéance **modifiable individuellement par période sélectionnée** (pré-remplie par un pas raisonnable, ex. +1 mois par période, mais éditable). Ajouter une commande Application de création groupée (`CreerEcheanciersCommand` acceptant une liste de `PeriodeFraisId`+`Echeance`), transactionnelle (tout ou rien).
- **Paiement groupé** : dans `EnregistrerPaiementViewModel`, remplacer la sélection unique par une **liste à cases à cocher** des échéanciers au solde > 0, avec un total calculé, et une commande de paiement acceptant une liste d'`EcheancierId` (répartissant le montant payé proportionnellement ou au choix de l'utilisateur échéance par échéance).

Maquette (assignation) :
```
Assigner des frais — Dupont Aïcha
┌───────────────────────────────────────────┐
│ Type de frais : [Scolarité ▾]              │
│ Périodes :                                 │
│  [x] Trimestre 1   Échéance : 15/10/2026   │
│  [x] Trimestre 2   Échéance : 15/01/2027   │
│  [x] Trimestre 3   Échéance : 15/04/2027   │
│ Montant par période : [25 000] FCFA        │
│                          [Assigner (3)]    │
└───────────────────────────────────────────┘
```

**7. Impacts techniques.** Application : nouvelles commandes (`CreerEcheanciersCommand`, paiement multi-échéances). Api : nouveaux endpoints (ou extension des existants). Client : refonte des 2 modales (multi-sélection). Pas de migration (modèle `Echeancier`/`Paiement` déjà adapté, chaque paiement reste lié à un seul `EcheancierId` — répartir côté application en plusieurs `Paiement` si plusieurs échéances payées en une fois, pas un `Paiement` à cheval sur plusieurs échéanciers).

**8. Plan de tests.** Unitaire : assigner 3 périodes en une action → 3 `Echeancier` créés avec dates distinctes ; échec partiel → rollback complet (transaction). Paiement groupé : sélectionner 2 échéanciers, payer un montant → 2 `Paiement` créés, soldes mis à jour correctement.

**9. Complexité et risques.** Moyenne (refonte UI + nouvelles commandes transactionnelles). Risque faible sur les données existantes (aucune migration de schéma).

### 13.2 Traçabilité, historique et rappels

**1. Compréhension.** Savoir qui n'a jamais reçu d'assignation, le nombre d'assignations par élève, la situation pour une assignation donnée ; éviter les oublis.

**2. État actuel (prouvé).** **Aucun des trois rapports demandés n'existe** :
- **(a) Élèves jamais assignés** : `FinancesViewModel.RafraichirLignes()` fait `_echeanciers.GroupBy(e => e.EleveId)` (ligne 422) — ne groupe que sur les élèves **ayant déjà au moins un échéancier**. Un élève sans aucun `Echeancier` n'apparaît dans **aucune** ligne, et aucune requête inverse (élèves de `_eleves` absents de `_echeanciers`) n'existe nulle part dans le dépôt.
- **(b) Nombre d'assignations par élève** : pas de compteur agrégé pour tous les élèves ; seule la fiche élève (onglet Finances) permet de les compter manuellement, un élève à la fois.
- **(c) Situation pour UNE assignation donnée** : aucun `GroupBy` par `(TypeFraisId, PeriodeFraisId)` dans tout le dépôt — `FinancesViewModel` groupe uniquement par élève (toutes périodes/types confondus).
- **Aucun mécanisme de rappel/relance** — **absence documentée explicitement dans le code lui-même** : *« "Envoyer un rappel" est retiré : aucun canal d'envoi (SMS/e-mail) n'existe dans ce projet — l'inventer mentirait à l'écran. »* (`FinancesViewModel.cs:44-46`). Seuls des indicateurs passifs existent : filtre `EnRetard`/`Impaye` et carte de stats « En retard », agrégés par élève, toutes assignations confondues.

**4. Cause racine.** Le seul écran de synthèse existant (`FinancesViewModel`) a été conçu pour une vue « argent qui rentre » centrée sur l'élève (qui doit combien), jamais pour une vue centrée sur l'assignation (qui a reçu quoi) ni pour le croisement négatif (qui n'a rien reçu).

**5. Avis sur la proposition.** Votre proposition (« onglet Historique des assignations » avec tableau de tous les élèves, filtres, rappels) **va dans la bonne direction**, mais la partie « rappels » doit être tempérée : sans canal d'envoi réel (SMS/e-mail), un vrai rappel actif n'est pas honnête à afficher (même politique déjà appliquée pour "Imprimer"/"Envoyer un rappel" ailleurs dans le code). **Recommandation : construire l'onglet avec un rapport fiable (a/b/c) et des indicateurs visuels de retard/oubli, mais pas un faux bouton "Envoyer"**, à moins qu'un canal réel (SMS/e-mail) soit effectivement mis en place en parallèle.

**6. Recommandation finale.** Nouvel onglet **« Assignations »** (ou section de `FinancesViewModel`) avec :
- Tableau de **tous les élèves actifs** (pas seulement ceux ayant un échéancier), avec colonne « Nombre d'assignations reçues » (0 si jamais assigné — visuellement distinct, ex. badge rouge « Aucune assignation »).
- Filtres : type de frais, période, « jamais assigné » (case à cocher dédiée), nombre d'assignations (0 / 1+ / toutes reçues selon le nombre de périodes actives).
- Vue détail « par assignation » : sélectionner un type de frais + une période → liste de tous les élèves concernés avec leur statut (payé/partiel/impayé).
- Indicateur « Oublis probables » = élèves actifs sans aucune assignation alors que d'autres élèves du même niveau/classe en ont une pour la période en cours (détection d'incohérence, pas un rappel actif).

**7. Impacts techniques.** Application : nouvelles requêtes (élèves sans échéancier, agrégation par assignation). Client : nouvel onglet/écran. Pas de migration.

**8. Plan de tests.** Unitaire : la requête « élèves jamais assignés » renvoie bien les élèves actifs sans aucun `Echeancier` ; l'agrégation par assignation groupe correctement par `(TypeFraisId, PeriodeFraisId)`. E2E : filtrer « jamais assigné » sur une classe test, vérifier l'exhaustivité.

**9. Complexité et risques.** Moyenne (nouvelles requêtes d'agrégation sur potentiellement beaucoup d'élèves — attention à la performance si non paginé).

---

## Point 14 — Documents

### 14.1 Audit exhaustif

**1. Compréhension.** Auditer tous les onglets/boutons de l'interface Documents.

**2. État actuel (prouvé) — bilan largement positif.** `DocumentsView.axaml`/`DocumentsViewModel.cs` est un **agrégateur réel** (Reçus + Bulletins + Documents générés), réécrit le 2026-09-20. Recherche, filtre par type (6 options), tri par colonne, pagination, sélection groupée, génération, suppression, consultation (« Voir ») : **tous fonctionnels et dynamiques**, câblés sur de vrais repositories (`IDocumentGenereRepository`, `IRecuRepository`, etc.).

**3. Inventaire exhaustif du non-dynamique.**
| Élément | Emplacement | Problème | Action |
|---|---|---|---|
| Bouton « Télécharger » (Attestation/Certificat/CarteScolaire) | ligne de tableau | **Dynamique mais dégradé** : produit un fichier `.txt` brut reconstruit à la volée, aucun PDF/DOCX, aucun fichier réel stocké côté serveur | Brancher une vraie génération PDF/DOCX (§14.4) |
| Bouton « Filtrer » isolé | — | **Absent, retiré intentionnellement** (jugé redondant avec le ComboBox de type) | Aucune action — décision déjà correcte, à documenter comme telle |
| « Imprimer » | partout dans le module | **Absent**, documenté explicitement dans le code : *« aucune capacité PDF/impression réelle n'existe dans ce projet »* | Brancher une fois l'export PDF disponible (§14.4) |

Aucun autre élément factice trouvé sur cet écran précis — c'est le constat le plus propre de tout l'audit.

**4. Cause racine.** Le seul défaut réel (téléchargement en `.txt`) découle directement de l'absence de bibliothèque PDF/DOCX dans le projet (voir 14.4), pas d'un défaut de câblage.

**6. Recommandation finale.** Conserver l'écran tel quel pour tout ce qui est déjà dynamique. Prioriser la génération PDF réelle (14.4) qui, une fois en place, permettra de brancher « Télécharger » proprement et de réintroduire « Imprimer » honnêtement.

**7. Impacts techniques.** Dépend entièrement de 14.4.

**8. Plan de tests.** Non-régression sur les fonctionnalités déjà correctes (recherche/tri/filtre/pagination/sélection).

**9. Complexité et risques.** Faible pour cet écran en lui-même ; la vraie complexité est dans 14.4.

### 14.3 Supprimer le type « Attestation »

**1. Compréhension.** Retirer le type de document « Attestation ».

**2. État actuel (prouvé).** Deux notions distinctes nommées « TypeDocument » à ne pas confondre : (1) l'entité Domain `TypeDocument` (table libre pour les pièces du dossier élève, « Attestation » n'y existe pas en dur) ; (2) l'**enum client** `DocumentLigne.TypeDocument { Bulletin, Recu, Attestation, Certificat, CarteScolaire }`, qui est la vraie cible de la demande. Côté serveur, `DocumentGenere.TypeDocument` est une **string libre** (`"attestation_scolarite"`), sans liste blanche — **aucun impact serveur/Domain/Infrastructure** à la suppression.

**3. Références à nettoyer** (recensées exhaustivement) : `DocumentLigne.cs` (valeur d'enum, libellé, badge), `DocumentsViewModel.cs` (dictionnaire de mapping, option de filtre, texte du `.txt` généré, libellé/initiales), `GenererDocumentViewModel.cs` (option de la ComboBox + valeur par défaut à rebasculer sur Certificat/CarteScolaire), et 2 fichiers de tests (`GenererDocumentViewModelTests.cs`, `DocumentsViewModelTests.cs`, 5 occurrences au total).

**4. Risque identifié par l'audit, à anticiper.** Les lignes `DocumentGenere` déjà en base avec `TypeDocument = "attestation_scolarite"` **ne seraient plus reconnues** par le dictionnaire client (`TryGetValue` échoue silencieusement, `continue`) → ces documents déjà générés **disparaîtraient silencieusement de l'écran Documents**, sans erreur ni message.

**6. Recommandation finale.** Avant de supprimer la valeur d'enum, soit (a) migrer/réaffecter en base les `DocumentGenere` existants de type `"attestation_scolarite"` vers un autre type cohérent (ex. Certificat), soit (b) garder une entrée de compatibilité en lecture seule (affichée mais sans possibilité d'en créer de nouvelles) pour ne pas faire disparaître silencieusement l'historique. Recommandation : (a), avec vérification préalable du nombre de lignes concernées.

**7. Impacts techniques.** Client uniquement (5 fichiers + tests). Pas de migration de schéma (string libre), mais script de données ponctuel recommandé si des lignes existantes utilisent ce type.

**8. Plan de tests.** Vérifier qu'aucun document « Attestation » existant ne disparaît silencieusement après la suppression (test de migration de données si (a) choisi).

**9. Complexité et risques.** Faible techniquement, mais **risque de perte de visibilité silencieuse sur des documents déjà générés** si la vérification préalable (4) est sautée — à traiter avec soin.

### 14.4 Formats DOCX et PDF (Bulletin, Reçu, Certificat de scolarité)

**1. Compréhension.** Ces 3 documents doivent être exportables en PDF et DOCX.

**2. État actuel (prouvé).** **Aucune bibliothèque PDF ou DOCX n'est référencée dans aucun `.csproj` du projet** (recherche exhaustive de QuestPDF/iTextSharp/PdfSharp/OpenXml/EPPlus/DocX : zéro résultat). Les 3 documents sont des **aperçus écran Avalonia natifs uniquement** (`BulletinView.axaml`, `RecuView.axaml`, `CertificatView.axaml`, patron `.doc-sheet` reproduisant une maquette HTML d'origine). Le bouton « Imprimer » des maquettes HTML a été **consciemment retiré** lors du portage, documenté explicitement dans chacun des 4 commentaires de tête correspondants : *« aucune capacité PDF/impression réelle n'existe dans ce projet »*.

**4. Cause racine.** Absence totale d'infrastructure de génération de documents mis en forme — pas un bug, un chantier jamais entamé.

**6. Recommandation finale.** C'est le **chantier technique transverse le plus important de tout l'audit** (mécanisme §4.6 « Génération de documents »), car il conditionne Bulletin (Point 2.6), Reçu (14.5) et Certificat. Choix recommandé : **QuestPDF** pour le PDF (licence communautaire gratuite pour ce profil d'usage, API C# pure sans dépendance native, cohérent avec .NET 10/Avalonia multi-plateforme) + **DocumentFormat.OpenXml** pour le DOCX. Construire **un seul moteur de rendu commun**, piloté par un modèle de données partagé (pas un rendu par document dupliqué), que Bulletin/Reçu/Certificat consomment chacun avec leur propre gabarit de mise en page — réutilisant le mécanisme `GabaritBulletin` déjà conçu au Point 2.6 et en l'étendant aux 2 autres documents.

**7. Impacts techniques.** Nouvelles dépendances (QuestPDF, OpenXml) dans `GenieSoft.Client` ou une nouvelle bibliothèque partagée. Nouveau service `IGenerateurDocument` (Pdf/Docx) consommé par Bulletin/Reçu/Certificat. Pas de migration de données.

**8. Plan de tests.** Unitaire : génération PDF/DOCX produit un fichier non vide, structure attendue (en-tête, corps, pied) pour chacun des 3 documents. E2E : télécharger un Reçu en PDF depuis l'écran, l'ouvrir, vérifier les données affichées correspondent à l'écran.

**9. Complexité et risques.** **Élevée** — nouveau socle technique transverse, à mutualiser avec le Point 2.6 (Bulletins) pour ne pas construire 2 moteurs de rendu différents. À traiter après la refonte du gabarit Bulletin (dépendance).

### 14.5 Reçu de paiement

**1. Compréhension.** Le reçu doit porter le logo de l'école, les bonnes informations, un contenu entièrement dynamique.

**2. État actuel (prouvé).** **Le logo est absent** : `PreparateurLogo` n'est appelé ni dans `RecuViewModel.cs` ni `RecuView.axaml` (seul `ParametresIdentiteView` l'utilise, pour l'upload) ; `RecuView.axaml` ne contient **aucun élément `<Image>`**. Même constat pour `CertificatView.axaml`/`CarteScolaireView.axaml`.

**Données affichées — partiellement dynamiques** : élève, matricule, classe, mode de paiement, numéro de reçu, date, motif, montant, solde restant sont **tous dynamiques**, résolus via les vrais repositories. En revanche :
- Nom de l'établissement (« Complexe Scolaire Le Sahel ») et adresse/code établissement : **littéraux en dur** dans le XAML (`RecuView.axaml:83-84`), jamais liés à l'entité Établissement réelle.
- Signataires (« Halima Garba, Secrétariat » / « Amadou Souley, Directeur » / « Parent ou tuteur ») : **littéraux en dur** (`:228,232,236`), alors que l'entité Établissement expose déjà `NomSignataire`/`FonctionSignataire` (`ServiceEtablissement.cs:23`) — simplement jamais branchés sur cet écran.

**4. Cause racine.** Écart d'intégration : les champs dynamiques existent déjà au niveau Établissement (logo, signataires), mais `RecuView`/`RecuViewModel` n'ont jamais été mis à jour pour les consommer — probablement un reçu construit avant que ces champs d'Établissement n'existent ou sans synchronisation ultérieure.

**6. Recommandation finale.** Brancher `LogoUrl`, `NomSignataire`, `FonctionSignataire` (et nom/adresse réels de l'établissement, déjà consultables via `IEtablissementRepository`/`ServiceEtablissement`) sur `RecuViewModel`/`RecuView.axaml`, en remplaçant les 5 littéraux identifiés par des bindings réels. Appliquer le même correctif à `CertificatView`/`CarteScolaireView` (même défaut constaté). Une fois le moteur PDF/DOCX en place (14.4), le logo doit apparaître dans le document exporté exactement comme à l'écran.

**7. Impacts techniques.** Client uniquement (`RecuViewModel.cs`, `RecuView.axaml`, + Certificat/CarteScolaire par cohérence). Aucune migration (les champs Établissement existent déjà).

**8. Plan de tests.** Unitaire : `RecuViewModel` expose bien `LogoUrl`/`NomSignataire`/`FonctionSignataire` de l'établissement réel. E2E : configurer un logo et des signataires dans Paramètres > Identité, vérifier qu'ils apparaissent sur le Reçu/Certificat.

**9. Complexité et risques.** Faible — les données existent déjà, il ne s'agit que de les lier à l'écran.

---

## Mécanismes transverses (§4.6)

Rappel du principe : concevoir **une fois** chaque mécanisme demandé à répétition dans le cahier des charges, puis l'appliquer uniformément — plutôt que de le recorriger module par module.

### Archiver / Réactiver

**Constat transverse.** Le socle technique existe déjà et fonctionne : `EntiteBase.MarquerSupprime`/`Restaurer` (`src/GenieSoft.Domain/Common/EntiteBase.cs:18-44`), soft-delete + flag `EstSupprime`, réactivation qui se synchronise vers les autres postes. Le patron **complet** (Application + Api + permission + Client, avec filtre Actifs/Archivés/Tous) est déjà implémenté pour **`NiveauClasse`** et **`Enseignant`** (celui-ci avec son propre mécanisme Actif/Inactif). Mais son application est **incohérente** à travers le projet :

| Entité | Archiver câblé ? | Réactiver câblé ? |
|---|---|---|
| Élève | ✅ (Point 5.1) | ✅ |
| NiveauClasse | ✅ | ✅ |
| Enseignant | ✅ | ✅ |
| Matière | ✅ (Point 10.1) | ❌ absent |
| Stage | ✅ | ❌ absent (Point 9.1) |
| Classe | ❌ bouton inerte (Point 7.5) | ❌ absent |

**Recommandation unique.** Formaliser un **patron de référence unique et documenté** (gabarit de commande Application `Archiver<Entite>`/`Reactiver<Entite>`, gabarit d'endpoint Api, convention de nommage de permission `<entite>.archiver`, convention `CodesPermission.cs`, convention de filtre `FiltreStatut{Actifs|Archives|Tous}` côté Client) à partir du patron `NiveauClasse` déjà éprouvé, puis l'appliquer mécaniquement à Classe, Matière et Stage pour fermer les 3 écarts du tableau ci-dessus. Ne jamais implémenter l'archivage d'une nouvelle entité sans sa contrepartie Réactiver dans le même lot.

### Historique / traçabilité

**Constat transverse.** `JournalAudit` (qui/quoi/quand/ancienne→nouvelle valeur) existe et fonctionne bien pour Finances, Utilisateurs, Dépenses. Il n'est **branché ni sur Emploi du temps** (Point 8.2) **ni sur Examens** (Point 12.4) — deux modules explicitement demandés dans le cahier des charges comme devant conserver un historique.

**Recommandation unique.** Étendre `ModulesAudit`/`ActionsAudit` (`src/GenieSoft.Domain/Common/`) avec les entrées manquantes (`CreneauEdt`, `SessionExamen`), puis brancher `IJournalAuditRepository` sur les Handlers de ces deux modules, selon le patron déjà utilisé par `CreerPaiementHandler`/`CreerDepenseHandler` — aucune nouvelle conception nécessaire, juste une réplication disciplinée.

### Génération de documents (PDF/DOCX, logo)

**Constat transverse.** Aucune bibliothèque PDF/DOCX n'existe dans le projet (confirmé par Point 14.4). Bulletin, Reçu et Certificat sont chacun un **aperçu écran Avalonia isolé** (patron `.doc-sheet` dupliqué 3 fois), sans export réel. Le logo de l'établissement (`PreparateurLogo`, déjà fonctionnel) n'est exploité par **aucun** des 3 documents imprimables (Points 2.6, 14.5).

**Recommandation unique.** Construire **un seul moteur de rendu de documents** (recommandation technique : QuestPDF pour le PDF, OpenXml pour le DOCX — voir Point 14.4), consommé par les 3 cas d'usage (Bulletin, Reçu, Certificat) via un modèle de données commun + gabarit par document (réutilisant/étendant `GabaritBulletin`). Brancher le logo et les signataires d'établissement (déjà disponibles comme données) sur ce moteur unique, une fois pour les 3 documents, plutôt que 3 fois séparément.

### Zéro élément factice

**Constat transverse.** L'audit a recensé, module par module, les éléments non câblés restants : boutons sans `Command` (Classes : retour, imprimer, archiver ; Présence/Emploi du temps simulés sur la fiche Classe), cartes « Alertes » vides par construction (Classes, et historiquement Enseignants/Élèves), libellés en dur non calculés (« Dupliquer 2025-2026 »). **Bonne pratique déjà observée et à généraliser** : plusieurs modules documentent explicitement, en commentaire de tête de fichier, les éléments volontairement inertes et pourquoi (« hors périmètre brief D2 », « aucune capacité PDF dans ce projet », etc.) — cette discipline doit être maintenue pour tout nouvel écran, afin qu'un élément non câblé soit toujours **traçable et intentionnel**, jamais un oubli silencieux.

**Recommandation unique.** Lors de l'implémentation de chaque point validé, appliquer le test suivant à tout élément visible : *« si je clique/lis cette valeur, est-ce une vraie action/donnée, ou dois-je la retirer ? »* — jamais de troisième option laissée en l'état.

---

## Ordre d'implémentation justifié

Ordre recommandé pour la Phase 2, par dépendances et criticité (sécurité/bloquant d'abord, fondations avant les modules qui en dépendent) :

1. **Point 3.2 — Généraliser `GardeDroits` aux services locaux** (faille de sécurité ouverte, hors-ligne). Prioritaire absolu : touche tous les modules ci-dessous, à faire avant d'ajouter de nouvelles commandes locales (Archiver/Réactiver, etc.) qui reproduiraient le même trou.
2. **Point 4 — Anomalies de synchronisation (quarantaine)** : bloquant transverse, conditionne la fiabilité de tout ce qui suit (dont les nouvelles commandes créées aux points suivants, qui seraient sinon elles aussi mises en quarantaine). Diagnostic (Q4) avant correctif.
3. **Point 3.1 — Bug de connexion après création d'utilisateur** (dépend des réponses Q3, rapide à corriger pour le volet UI).
4. **Mécanisme transverse Archiver/Réactiver** (patron unique) — fondation réutilisée par les Points 7.5, 9.1, 10.1.
5. **Mécanisme transverse Historique/traçabilité** (`JournalAudit` généralisé) — fondation réutilisée par les Points 8.2, 12.4, et future traçabilité de 13.1/2.5.
6. **Point 1 — Vocabulaire des deux types de période** (cosmétique mais à figer *avant* Bulletins et Finance pour garder un vocabulaire cohérent — demandé explicitement par l'énoncé).
7. **Point 10 — Matières** et **Point 7 — Classes** (fondations pédagogiques : coefficients, affectations enseignant/matière) — *avant* Bulletins (2) et Emploi du temps (8), qui en dépendent (coefficients pour les moyennes, affectations pour les créneaux).
8. **Point 8 — Emploi du temps** (disponibilités bloquantes, historique, export) — dépend de Classes/Matières/Enseignants déjà stables.
9. **Point 11 — Présences** (correctif ciblé, faible complexité, indépendant du reste).
10. **Point 5 — Élèves** (archivage/réactivation déjà fonctionnel après le mécanisme transverse ; import CSV corrigible indépendamment).
11. **Point 9 — Stages** (après le mécanisme transverse Archiver/Réactiver, sinon indépendant).
12. **Point 6 — Modale Enseignant** (correctif transverse UI, indépendant, peut être fait à tout moment — autant tôt pour bénéficier à toutes les autres modales en cours de refonte).
13. **Point 12 — Examens** (retour en arrière, ajout de classe, détection auto) — après le mécanisme Historique (étape 5), dont il dépend directement.
14. **Point 13 — Finance** (assignation multi-périodes, traçabilité) — après Point 1 (vocabulaire périodes) et le mécanisme Historique.
15. **Point 2 — Notes & Bulletins** (le plus gros chantier, gabarit paramétrable) — après Points 1 (périodes), 7/10 (Classes/Matières stabilisées), et avant 14.4 pour profiter du même moteur PDF.
16. **Point 14 — Documents** (PDF/DOCX, Reçu, suppression Attestation) — moteur PDF/DOCX construit en synergie avec le Point 2.6 (Bulletins), dernier car il consomme les gabarits/entités stabilisées par tous les points précédents.

---

## Questions factuelles (récapitulatif)

- **Q3** (Point 3.1, connexion) : au moment du bug, étiez-vous **en ligne ou hors-ligne**, et quel **identifiant exact** avez-vous saisi ?
- **Q4** (Point 4, quarantaine) : ouvrir l'onglet Quarantaine et donner le **motif** de 5-10 anomalies + les tables concernées.
- **Q5** (Point 5.1, archivage élève) : que se passe-t-il exactement — bouton absent, message d'erreur affiché (lequel ?), ou rien ne change dans la liste ?
- **Q6** (synchronisation refusée, compte « surveillant », signalé en cours d'audit) : confirmez-vous le rôle **Vie scolaire** ? Quel est le **message d'erreur exact** ? Étiez-vous **en ligne ou hors-ligne** ?

---

**Fin de la Phase 1 — rapport complet (Points 1 à 14 + mécanismes transverses + ordre d'implémentation + questions factuelles).** Conformément au §5.3 du PROMPT : **STOP**, en attente de votre validation (« VALIDÉ », avec ou sans ajustements) avant tout début de la Phase 2.
