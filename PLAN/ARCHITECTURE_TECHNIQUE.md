# Architecture globale — GénieSchool

**GénieSchool** est un logiciel de gestion scolaire (SIS/ERP) pour le Niger — primaire, collège, lycée, enseignement général et professionnel. Contexte central pour toute décision technique : connectivité faible et irrégulière (~23 % de pénétration Internet fin 2025), usage mobile et mobile money déjà ancré, personnel administratif peu formé au numérique — d'où un impératif **hors-ligne d'abord** et une **simplicité d'usage** non négociable, en particulier côté parents/élèves.

**But de ce fichier :** structure complète et à jour de l'architecture — besoin, données, sécurité, technique, prototype. Il ne redécide rien : tout ce qui est tranché vit dans les sources ci-dessous, ce fichier les rend cherchables et reliées entre elles en un seul endroit.

## 0. Sources de vérité (ordre de préséance)

| Rang | Source | Contenu | Statut |
|---|---|---|---|
| 1 | [`Synthese_GenieSoft_Gestion_Scolaire.docx`](Synthese_GenieSoft_Gestion_Scolaire.docx) | Parties A-G : cadrage, besoins, spécifications/UC, schéma de données complet, sécurité/permissions/cycles de vie, architecture technique | **Source de vérité**, la plus à jour |
| 2 | [`Etude_Besoins_Gestion_Scolaire_Niger.docx`](Etude_Besoins_Gestion_Scolaire_Niger.docx) | Étude de besoins v1.0 (août 2026), 24 parties taguées FAIT/HYPOTHÈSE/RECOMMANDATION | Source de vérité pour le contexte marché/terrain |
| 3 | Ce fichier | Index consolidé + liens vers le dépôt + points réellement ouverts | Dérivé des sources 1-2 |
| 4 | [`schema_geniesoft.dbml`](schema_geniesoft.dbml) | Schéma v3.0, 59 tables/16 enums/149 relations, importable sur dbdiagram.io | Identique à la Partie E du docx — référence de champs exacte |
| 5 | [`Ma-maquette/prototype/`](Ma-maquette/prototype/) | Maquette HTML/CSS/JS — 37 écrans, référence de **design** à transcrire | Non normatif pour les données/règles métier |
| — | `Matrice_permission` | Brouillon de permissions | **Dépassé** — entièrement remplacé par la Partie F du docx (§5 ci-dessous) |

---

## 1. Vue d'ensemble

**MVP (Must Have)** : dossier élève, inscription, classes, rôles de base, saisie des notes + moyenne pondérée/rang, bulletin automatique, présences, frais scolaires + paiements partiels + reçus numérotés, mode hors-ligne avec synchronisation différée, emploi du temps simple, certificat de scolarité, appli mobile Android-first, sauvegardes automatiques.

**Stack décidée, en un coup d'œil :**

| | Décision |
|---|---|
| Langage/plateforme | **100 % C#/.NET** — adéquation avec l'équipe (2 développeurs C#), pas mérite technique abstrait ; comparée explicitement à Flutter et .NET MAUI avant de trancher |
| Client mobile + bureau | **Avalonia UI** (rendu Skia, comme Flutter) — un seul code pour Android (terrain, enseignants) et Windows (secrétariat, direction) |
| Backend/API | **ASP.NET Core Web API**, REST/HTTP/JSON |
| ORM | **Entity Framework Core des deux côtés** (Npgsql/PostgreSQL serveur, natif/SQLite client), entités C# **partagées** via un projet commun |
| Base centrale | **PostgreSQL** — Row-Level Security (cloisonnement multi-établissement), JSONB |
| Base locale | **SQLite** — un fichier par appareil |
| Hébergement test | **Render** |
| Hébergement prod | **Azure App Service (Linux) + Azure Database for PostgreSQL**, région France Central |
| Organisation du code | **Clean Architecture** (Domain/Application/Infrastructure/Api/Client) |
| Projet client | **`GenieSoft.Client`** (nom retenu, pas « Desktop ») |

⚠️ **Risque assumé, pas un détail** : le mobile Avalonia est nettement moins éprouvé en production que Flutter ou MAUI. Décidé sans le test empirique de validation initialement proposé. **Mitigation actée : tester la performance sur du matériel bas de gamme réel dès les premiers sprints** (écrans à listes longues : élèves, notes, paiements) — pas juste avant la sortie.

---

## 2. Périmètre fonctionnel — 28 domaines (Partie C.3)

Organisés par domaine fonctionnel, dans l'ordre proposé initialement par GénieSchool (Partie 17 de l'étude) :

| # | Domaine | Portée |
|---|---|---|
| 1 | Gestion des établissements | Fiche établissement (statut, niveaux, filières, sites) ; année scolaire/calendrier/trimestres ; multi-sites |
| 2 | Utilisateurs et droits | Comptes/rôles avec cumul possible ; permissions fines ; authentification, récupération de compte, journal d'audit |
| 3 | Élèves | Dossier complet (état civil, historique, documents) ; inscription/réinscription/transfert/sortie/archivage ; statuts souples |
| 4 | Parents/tuteurs | Fiche tuteur liée à plusieurs élèves (fratries) ; préférences de communication ; accès portail (notes, présence, paiements) |
| 5 | Enseignants | Fiche, matières, classes, charge horaire ; suivi présence et remplacements |
| 6 | Classes | Création/organisation par niveau/filière ; affectation élèves et suivi de capacité |
| 7 | Niveaux | Paramétrage des niveaux (primaire → lycée) et de leurs règles propres |
| 8 | Filières | Filières générales (séries lycée) et professionnelles (CET/LET/CFPT) ; matières/coefficients par filière |
| 9 | Matières | Création, coefficients, volume horaire ; affectation classes/enseignants |
| 10 | Emplois du temps | Grilles horaires avec détection de conflits ; diffusion enseignants/élèves/parents |
| 11 | Présences | Appel élèves + pointage enseignants (hors-ligne inclus) ; justificatifs, statistiques d'assiduité, alertes de décrochage |
| 12 | Notes | Saisie par évaluation avec coefficients, calcul auto des moyennes ; cycle brouillon → soumis → validé |
| 13 | Examens | Examens internes et suivi des examens nationaux (candidats, résultats) |
| 14 | Bulletins | Génération auto dès validation, versionnage, impression et consultation numérique |
| 15 | Stages | Conventions, encadreurs, suivi périodique, évaluation, rapport |
| 16 | Cartes scolaires | Génération, impression, renouvellement, gestion des pertes |
| 17 | Financière | Frais/échéanciers/paiements partiels/reçus numérotés ; mobile money ; relances auto, remises, bourses |
| 18 | Comptable | Export SYSCOHADA / vers logiciel comptable tiers (avancé) |
| 19 | Documentaire | Génération et archivage des documents officiels |
| 20 | Communication | Messagerie interne, annonces, notifications individuelles multicanal (app + SMS) |
| 21 | Notifications | Paramétrage du canal par établissement et par famille |
| 22 | Statistiques | Effectifs, résultats, absentéisme, paiements — par classe/établissement/groupe |
| 23 | Rapports | Direction, enseignants, parents, à terme autorités de tutelle |
| 24 | Archives | Conservation longue durée (dossiers, notes, diplômes) |
| 25 | Paramètres | Centralisation de tous les éléments configurables |
| 26 | Sécurité | Chiffrement, sauvegardes auto, séparation stricte des données entre établissements |
| 27 | Automatisation | Calculs auto, relances auto, génération auto de documents |
| 28 | Intelligence artificielle | Fonctions ciblées uniquement — pas d'IA ajoutée par effet de mode |

**Enseignement général** : 27 domaines sur 28 (tous sauf Stages). Spécificités par niveau — Primaire (un seul enseignant/classe, cahier simple), Collège (coefficients différenciés, préparation BEPC), Lycée général (séries, préparation Bac via OBEECS).

**Enseignement professionnel** : 28 sur 28 (seul track à couvrir Stages). Filières CET/LET/CFPT, évaluation théorie+pratique, diplômes CAP/BEP/Bac pro/BTS, module Stages détaillé (répertoire d'entreprises, convention, encadreur + enseignant référent, grille d'évaluation, rapport de stage intégré à la validation du diplôme).

---

## 3. Cas d'utilisation — 25 UC (Partie C.6/C.9)

Base directe pour la spécification technique et les tests fonctionnels — chaque UC est rédigée avec acteur principal, précondition, scénario nominal, règle mobilisée, cas limite et critères d'acceptation testables.

| UC | Titre | Acteur principal | Domaine |
|---|---|---|---|
| UC-001 | Inscrire un élève | Secrétaire / agent d'accueil | 3 — Élèves |
| UC-002 | Saisir et valider les notes d'un trimestre | Enseignant → Directeur des études | 12 — Notes |
| UC-003 | Générer un bulletin | Système (automatique à validation) | 14 — Bulletins |
| UC-004 | Enregistrer une absence et son justificatif | Surveillant général / Enseignant | 11 — Présences |
| UC-005 | Enregistrer un paiement partiel | Comptable / Secrétaire | 17 — Financière |
| UC-006 | Affecter et suivre un stage professionnel | Responsable des stages | 15 — Stages |
| UC-007 | Transférer un élève vers un autre établissement | Direction / Secrétariat | 3 — Élèves |
| UC-008 | Générer une carte scolaire | Secrétariat | 16 — Cartes scolaires |
| UC-009 | Se connecter | Tout utilisateur | 2 — Utilisateurs |
| UC-010 | Réinitialiser un mot de passe oublié | Tout utilisateur | 2 — Utilisateurs |
| UC-011 | Créer un compte et attribuer des rôles | Directeur / Responsable informatique | 2 — Utilisateurs |
| UC-012 | Provisionner un nouvel établissement | Support technique GénieSchool | 1 — Établissements |
| UC-013 | Configurer la fiche établissement et l'année scolaire | Directeur | 1 — Établissements |
| UC-014 | Consulter et modifier les paramètres de l'établissement | Directeur | 25 — Paramètres |
| UC-015 | Révoquer l'accès d'un appareil | Responsable informatique | 26 — Sécurité |
| UC-016 | Consulter le journal d'audit | Directeur / Responsable informatique | 26 — Sécurité |
| UC-017 | Configurer les niveaux scolaires de l'établissement | Directeur | 7 — Niveaux |
| UC-018 | Créer et organiser les classes de l'année | Directeur / Directeur des études | 6 — Classes |
| UC-019 | Configurer les filières (structure minimale V1) | Directeur | 8 — Filières |
| UC-020 | Définir les matières et leurs coefficients | Directeur des études | 9 — Matières |
| UC-021 | Créer une fiche enseignant et l'affecter à des classes/matières | Directeur / Directeur des études | 5 — Enseignants |
| UC-022 | Consulter le dossier et le bulletin d'un enfant (portail parent) | Parent / Tuteur | 4 — Parents/tuteurs |
| UC-023 | Suivre les candidats à un examen national | Directeur des études / Secrétariat | 13 — Examens |
| UC-024 | Recevoir une notification in-app liée à un événement | Parent/Tuteur, Enseignant | 20/21 — Communication |
| UC-025 | Consulter le tableau de bord de l'établissement | Directeur / Directeur des études | 22 — Statistiques |

**Domaines sans nouvelle UC dédiée** (périmètre déjà couvert par une UC existante ou explicitement hors V1) : Domaine 19 (Documentaire, couvert par UC-003/UC-005), Domaine 27 (Automatisation, couvert par UC-002/UC-003/UC-020). Domaines 18 (Comptable), 23 (Rapports), 24 (Archives), 28 (IA) : **hors V1**.

---

## 4. Modèle de données — 59 tables / 16 enums / 149 relations (Partie E)

Schéma v3.0, régénéré à partir de la conception d'origine (« l'ami », 53 tables, structure et noms préservés), complétée par 5 tables manquantes puis durcie pour le multi-établissement. Détail exact des champs : [`schema_geniesoft.dbml`](schema_geniesoft.dbml) (format DBML, importable sur dbdiagram.io).

**Principes structurants, à respecter dans tout ajout futur :**
- **`etablissement_id` sur (quasi) toutes les tables** — cloisonnement multi-établissement par filtrage direct, cohérent avec la Row-Level Security PostgreSQL. Ajouté à 8 tables qui ne l'avaient pas dans la conception d'origine.
- **`appareil_id` + `version` sur les tables synchronisées hors-ligne** — remplace les vecteurs d'horloge (topologie en étoile, pas pair-à-pair) : un numéro de version + horodatage par ligne suffit pour détecter un conflit.
- **Enum réservé aux états techniques de workflow** (ex. `statut_evaluation`) ; **table de référence** (`systeme` + `etablissement_id` nullable) pour toute liste métier personnalisable (ex. `StatutEleve`, `TypeIncident`) — un enum garantit qu'un champ ne peut jamais sortir de sa liste, une table de référence permet à un établissement d'ajouter sa propre valeur sans migration.
- **Horodatage systématique** — `date_creation`/`date_modification` sur (quasi) toutes les tables.

### 4.1 — Les 16 enums (états de workflow uniquement)

| Enum | Valeurs |
|---|---|
| `statut_evaluation` | brouillon · soumise · validee |
| `statut_presence` | present · absent · retard |
| `statut_justification` | en_attente · justifiee · non_justifiee |
| `statut_autorisation_sortie` | en_attente · approuvee · utilisee · expiree |
| `statut_alerte` | active · traitee · ignoree |
| `type_alerte` | absences_repetees · retards_repetes · decrochage |
| `gravite_incident` | mineure · moderee · grave · tres_grave |
| `statut_incident` | signale · en_cours_traitement · traite · classe_sans_suite |
| `statut_sanction` | proposee · validee · en_cours · terminee · annulee |
| `statut_echeancier` | actif · solde · en_retard |
| `type_inscription` | nouvelle · reinscription · transfert |
| `statut_inscription` | provisoire · definitive |
| `statut_bulletin` | genere · publie · corrige |
| `statut_synchronisation` | en_cours · terminee · echouee |
| `statut_conflit` | detecte · en_analyse · resolu · ignore |
| `statut_paiement_eleve` | a_jour · partiel · en_retard · solde |

### 4.2 — Les 59 tables, par groupe

**Groupe 1 — Ajouts (5)** — tables absentes du schéma d'origine, ajoutées pour couvrir des besoins MUST HAVE de l'étude :
- `Pays` — référentiel d'expansion (ministère, devise, examens nationaux, opérateurs mobile money en JSONB) — un seul enregistrement au lancement (Niger), pensé pour ne rien coder en dur.
- `Cycle` — primaire / général / professionnel (⚠️ à ne pas confondre avec le sens « Primaire/Collège/Lycée » utilisé ailleurs — voir §8).
- `EtablissementCycle` — quels cycles un établissement a activés (l'interrupteur).
- `Filiere` — séries de lycée général et spécialités professionnelles (CET/LET/CFPT).
- `CreneauEDT` — emploi du temps (Domaine 10), absent du schéma source, MUST HAVE de l'étude.

**Groupe 2 — Référentiel pédagogique (7)** : `Etablissement` (champs estimés — seule table jamais visible comme boîte distincte dans le schéma source), `NiveauClasse`, `Matiere`, `StatutEnseignant`, `Enseignant`, `Classe`, `AffectationEnseignant` (enseignant × classe × matière × coefficient × professeur principal).

**Groupe 3 — Année, évaluation, notation (8)** : `AnneeScolaire`, `PeriodeNotation` (trimestres), `CoefficientMatiere` (par niveau et année), `BaremeNotation`, `TypeEvaluation`, `Evaluation` (cycle brouillon→soumise→validée), `Note`, `JournalAuditNotes` (traçabilité de toute correction après validation).

**Groupe 4 — Vie scolaire et discipline (9)** : `MotifAbsence`, `Presence`, `AutorisationSortie`, `AlerteAbsence` (seuil d'absentéisme/décrochage), `TypeIncident`, `IncidentDisciplinaire`, `TypeSanction`, `Sanction`, `SynthesePeriodeEleve` (moyennes/rang par élève et période, dénormalisé pour performance).

**Groupe 5 — Finances (7)** : `TypeFrais`, `PeriodeFrais` (tranches), `Echeancier` (par élève × type × période), `ModePaiement`, `Recu` (numéroté, séquentiel, jamais supprimé — annulé avec motif), `Paiement` (toujours un ajout, jamais une fusion — voir §6), `SyntheseFinanciereEleve`.

**Groupe 6 — Élèves, tuteurs, documents, historique (9)** : `StatutEleve`, `Eleve` (⚠️ `prenom`/`nom` séparés, contrairement à `Utilisateur.nom_complet`), `Tuteur` (⚠️ pas de champ email — voir §8), `EleveTuteur` (fratries, table de jointure), `TypeDocument`, `DocumentEleve`, `HistoriqueScolaire`, `HistoriqueStatutEleve` (ancien/nouveau statut en texte libre, volontairement pas de FK — instantané indépendant d'un renommage futur), `Inscription`.

**Groupe 7 — Sécurité et permissions (6)** : `Utilisateur` (⚠️ `nom_complet` unique, pas de `prenom`/`nom` séparés ; `verrouille_jusqu_a` en timestamp, pas boolean), `Role` (`etablissement_id` nullable — null = rôle système partagé), `Permission` (reste global à dessein : décrit une capacité du logiciel, pas une donnée d'établissement), `UtilisateurRole` (cumul natif, `role_principal` = confort d'affichage), `RolePermission`, `JournalAudit`.

**Groupe 8 — Synchronisation hors-ligne (3)** : `Appareil`, `JournalSynchronisation`, `JournalConflit`.

**Groupe 9 — Documents générés et bulletins (5)** : `DocumentGenere`, `GabaritBulletin` (`validation_avant_publication` — false par défaut), `Bulletin` (versionné — une correction crée une nouvelle version, l'ancienne reste consultable), `LigneBulletin` (instantané figé : `nom_matiere`/`nom_enseignant`/`coefficient` recopiés au moment de la génération, indépendants d'un changement ultérieur), `SyntheseBulletin`.

---

## 5. Sécurité et permissions — RBAC (Partie F, entièrement tranchée)

### 5.1 — Les 12 rôles (F.1)

11 acteurs de l'étude des besoins + 1 rôle ajouté par nécessité opérationnelle.

| # | Rôle | Attribuable via UC-011 ? |
|---|---|---|
| 1 | Directeur / Proviseur / Censeur | Oui |
| 2 | Directeur des études / Responsable pédagogique | Oui |
| 3 | Surveillant général | Oui |
| 4 | Secrétaire / Agent d'accueil | Oui |
| 5 | Comptable / Économe | Oui |
| 6 | Enseignant | Oui |
| 7 | Élève | Oui (compte direct à partir du collège ; primaire → portail parent uniquement) |
| 8 | Parent / Tuteur | Oui |
| 9 | Responsable des stages | Oui |
| 10 | Responsable informatique de l'établissement | Oui |
| 11 | Autorité de tutelle (inspection, ministère) | **Non — exclu de `RolePermission`** jusqu'à la phase FUTURE (interopérabilité EMIS) |
| 12 | Support technique GénieSchool | Oui, mais **zéro accès aux données métier**, même en urgence |

→ **10 rôles réellement attribuables** en V1.

### 5.2 — Matrice de permissions (F.2) — synthèse par rôle

Légende : C = Consulter · Cr = Créer · M = Modifier · S = Supprimer · V = Valider · A = Annuler · Ex = Exporter · Ad = Administrer.

| Rôle | Accès principal | Exclusions notables |
|---|---|---|
| Directeur | Établissement (C,M,Ad), Utilisateurs (C,Cr,M,S,Ad), Élèves (C tous,M,V), Bulletins (C,V,Ex), Finances (C consolidé, Ex), Audit (C) | Annulation de paiement, suppression de note validée — personne ne peut |
| Directeur des études | Notes/Évaluations (C,V), Bulletins (C,V,Ex), Emploi du temps (C,Cr,M), Coefficients (M) | Finances, discipline (sauf C), utilisateurs |
| Surveillant général | Présences (C,Cr,M hors-ligne), Discipline (C,Cr,M,V sanctions mineures) | Notes, finances, utilisateurs |
| Secrétaire | Élèves (C,Cr,M), Tuteurs (C,Cr,M), Documents admin (C,Cr,Ex), Finances (**Cr encaissement initial uniquement**) | Ne peut ni valider/annuler un reçu, ni exporter les rapports financiers (réservé au comptable) ; notes, discipline, utilisateurs |
| Comptable | Finances (C,Cr,M,V,A annulation reçu,Ex) | Notes, discipline, emploi du temps |
| Enseignant | Élèves de ses classes (C), Notes (C,Cr,M avant validation), Présences de ses classes (C,Cr) | Finances, utilisateurs, discipline (sauf C) |
| Élève | Notes/Bulletins/Emploi du temps/Présences **des siens uniquement** | **Aucun accès aux finances** |
| Parent/Tuteur | Notes/Bulletins/Présences/Finances **de ses enfants** (via `EleveTuteur`), Cr paiement (V2 mobile money) | Aucune donnée d'un élève non lié |
| Responsable des stages | Stages (C,Cr,M,V), Élèves filière pro (C) | Notes générales, finances, discipline |
| Responsable informatique | Utilisateurs/rôles (C,Cr,M,S,Ad), Audit/synchro (C,Ex), Appareils (C,Ad) | **Aucun accès métier** (notes, finances, discipline) — séparation stricte technique/métier |
| Autorité de tutelle *(exclu, voir F.5)* | Statistiques agrégées multi-établissements (C,Ex), Examens (C résultats agrégés) | Jamais de donnée individuelle d'élève |
| Support technique GénieSchool | Établissement (C tous), Utilisateurs (C, M déblocage uniquement), Audit (C tous établissements), Appareils (C,Ad) | **Zéro accès aux données métier**, même en urgence |

### 5.3 — Cumul de rôles (F.3)

**Principe retenu : union des permissions.** Les droits effectifs d'un utilisateur sont la somme de tous ses rôles cumulés, **simultanément, sans bascule ni sélection active** — un directeur aussi comptable voit les deux fonctions en même temps, sans changer de compte ni de mode.
- `role_principal` = **confort d'affichage seulement** (choix du tableau de bord par défaut à la connexion), jamais une restriction de capacité.
- **Capacité ≠ périmètre** : `UtilisateurRole` décrit ce qu'un utilisateur peut faire ; les tables d'affectation (`AffectationEnseignant`...) décrivent sur quoi — séparation volontaire.
- Une personne dans deux établissements différents relève de l'architecture multi-établissement (V3), pas du cumul de rôles.

### 5.4 — Cycles de vie des entités (F.4) — 13 entités

| Entité | États | Déclencheur / règle clé |
|---|---|---|
| `Evaluation` | brouillon → soumise → validée | Soumission par l'enseignant même incomplète ; validée par Directeur des études — irréversible sauf motif + `JournalAuditNotes` |
| `Inscription` | provisoire → définitive | Direction, dossier complet ou décision explicite d'accepter un dossier incomplet |
| `Eleve` | actif ↔ incomplet ↔ transféré ↔ archivé ↔ déplacé | Archivage **assisté** : liste proposée par le système en fin d'année, jamais automatique, validée par la direction |
| `Bulletin` | généré → publié → corrigé | Publication automatique par défaut, sauf `validation_avant_publication` activée ; correction = nouvelle version, l'ancienne reste consultable |
| `Echeancier` | actif → soldé / en_retard | **Entièrement automatique**, recalculé à chaque paiement/échéance |
| `AutorisationSortie` | en_attente → approuvée → utilisée / expirée | Expiration automatique si l'heure prévue passe sans utilisation |
| `AlerteAbsence` | active → traitée / ignorée | Génération automatique (seuil atteint) ; traitement par Surveillant général |
| `IncidentDisciplinaire` | signalé → en_cours_traitement → traité / classé_sans_suite | Signalé par Surveillant général, issue décidée par la Direction |
| `Sanction` | proposée → validée → en_cours → terminée / annulée | Annulation par la Direction, motif obligatoire |
| `JournalConflit` | détecté → en_analyse → résolu / ignoré | Détection automatique, pris en charge par Responsable informatique |
| `JournalSynchronisation` | en_cours → terminée / échouée | Entièrement automatique |
| `Recu` | actif → annulé | Comptable, motif obligatoire, **irréversible** (jamais réactivé, nouveau reçu émis) |
| `Note` | *(suit l'état de son `Evaluation`)* | Modification après validation seulement avec motif + trace |

**Recommandation actée (G.9)** : une **machine à états explicite** centralisant ces transitions, plutôt que des vérifications de statut dispersées dans le code.

### 5.5 — Décisions validées (F.5)

1. Secrétariat/finances : peut créer un encaissement, ne peut ni valider/annuler un reçu ni exporter (réservé au comptable).
2. Compte élève direct à partir du collège ; primaire → portail parent uniquement.
3. Autorité de tutelle exclue de `RolePermission` jusqu'à la phase FUTURE (interopérabilité EMIS) — pas même une ligne `Role` créée à l'avance.
4. Support technique GénieSchool : zéro accès aux données métier, même en urgence.
5. Cumul de rôles = union des permissions, pas de bascule de rôle actif.
6. `Sanction.motif_annulation` ajouté au schéma — cohérence avec `Recu`.
7. Publication du bulletin automatique par défaut ; `validation_avant_publication` en option sur `GabaritBulletin`.
8. Archivage de l'élève : assisté, jamais automatique pour tous, jamais purement manuel.

---

## 6. Architecture technique (Partie G)

### 6.1 — Organisation du code : Clean Architecture

```
GenieSoft.Domain              entités + règles métier pures, zéro dépendance
                               (mêmes classes C# utilisées par EF Core PostgreSQL ET SQLite)
GenieSoft.Application         un cas d'usage par UC (MediatR), interfaces (IEleveRepository...)
GenieSoft.Infrastructure      implémentations EF Core — PostgreSQL (serveur) ET SQLite (client)
                               dans LE MÊME projet, pas deux séparés
GenieSoft.Api                 ASP.NET Core — appelle Application (pas seulement Domain)
GenieSoft.Client              Avalonia, ViewModels — appelle Application
GenieSoft.Application.Tests   tests unitaires des règles métier (25 UC déjà rédigés en critères
                               d'acceptation testables)
```

**Pourquoi l'Api appelle Application (et pas seulement Domain)** : pour que la même logique métier (cascade de coefficient UC-020, verrouillage post-validation UC-002, résolution de conflit) vive **une seule fois**, réutilisée par l'implémentation SQLite (client hors-ligne) et PostgreSQL (serveur) — zéro duplication, zéro risque de divergence.

**Nuance à garder projet après projet** : rigueur Clean Architecture complète seulement sur les domaines à règles métier réelles (Notes, Bulletins, Paiements, Synchronisation) ; CRUD direct et léger sur les domaines administratifs simples (Niveaux, Matières, Paramètres) — risque de sur-ingénierie explicitement assumé avec une équipe de 2 développeurs.

### 6.2 — Patterns de code (prolongement G.8/G.9)

- **Repository / Unit of Work** — implicite : le `DbContext` EF Core EST le Unit of Work, une transaction = un `SaveChanges()` (ex. UC-005 : paiement + échéancier + reçu ensemble ou rien).
- **Mediator (MediatR)** — un cas d'usage par UC = une commande/requête avec un handler dédié, découplant Api et Client des détails d'Application.
- **CQRS léger** — chemins de lecture (UC-025, listes) séparés des chemins d'écriture (UC-002, UC-005), sans event sourcing complet.
- **Domain Events** — un événement métier (note validée, paiement enregistré) déclenche une notification (UC-024) sans coupler la validation au système de notification.
- **Machine à états explicite** — centralise les 13 cycles de vie (§5.4).

### 6.3 — Les 4 structures algorithmiques de `technologie` — verdict réel (G.9)

| Proposition | Verdict | Pourquoi |
|---|---|---|
| Timsort / Moteur des rangs | **Inutile tel quel** | Déjà l'algorithme de tri standard .NET ; ce qui compte est de documenter la règle de départage des ex-æquo (règle métier, pas un algorithme) |
| Deque / fenêtre glissante (absentéisme) | **Écarté** | Une requête SQL indexée sur `(eleve_id, date)` fait la même chose sans état mémoire à reconstruire au redémarrage |
| Map temporelle / index temporel | **Écarté** | `HistoriqueScolaire`/`HistoriqueStatutEleve` sont déjà cette structure, persistée ; cache mémoire à justifier seulement après mesure |
| Arbre à héritage / cascade de coefficient | **Conservé** (UC-020) | Vraie règle métier, vit dans `Domain` |

Principe général : **l'indexation de la base de données est le levier de performance par défaut** ; une structure en mémoire ne se justifie qu'après une mesure, jamais par anticipation.

### 6.4 — Synchronisation hors-ligne

- **Mécanique** — Push puis Pull, par lots, traitement idempotent. Topologie **en étoile** (chaque appareil ne parle qu'au serveur central) → pas besoin de vecteurs d'horloge (pair-à-pair) : **un numéro de version + horodatage par ligne suffit** (`appareil_id`/`version` du schéma).
- **Résolution de conflit — métier, au cas par cas, jamais un « dernier écrit gagne » générique :**
  - Donnée verrouillée après validation (note validée, bulletin publié) → modification hors-ligne **refusée** jusqu'à déverrouillage explicite.
  - Paiement → **toujours un ajout indépendant, jamais une fusion** — pour ne jamais perdre un encaissement, doublon détecté après coup via le numéro de reçu.
- **Trois ajouts d'ingénierie :**
  - **Outbox Pattern** côté serveur — écriture de donnée + effet de bord (notification, tableau de bord) dans la même transaction, publiés ensuite par un processus séparé.
  - **Clé d'idempotence explicite** par lot envoyé (générée côté client) — distincte de la détection de conflit par version.
  - **Retry avec délai croissant + disjoncteur (circuit breaker)** en cas d'échec répété.

### 6.5 — Sécurité, performance, évolution — compléments

- **Limitation de débit (rate limiting)** sur l'API — complète le verrouillage de compte (UC-009), qui ne protège pas contre des tentatives réparties sur plusieurs comptes.
- **Secrets via Azure Key Vault** (connexion PostgreSQL, futures clés mobile money) — jamais en dur.
- **Pagination systématique** sur toutes les listes — lié au risque de performance Avalonia.
- **Versionnage de l'API** — un appareil peut ne pas synchroniser pendant des semaines ; sans version explicite, une évolution serveur casserait un appareil pas à jour.
- **Migrations EF Core** disciplinées — jamais de modification de schéma en prod sans migration versionnée.
- Pas de système de feature flags dédié : la table `Paramètres` (Domaine 25) permet déjà l'activation progressive par établissement.

---

## 7. Prototype UI — état actuel (37 écrans, `Ma-maquette/prototype/`)

Référence de **design** (HTML/CSS/JS vanilla) à transcrire en Avalonia — pas normatif pour les données/règles métier. Un seul élève-exemple pleinement détaillé (**Aminata Souleymane, 3ème A**) ; zéro nom inventé dans les écrans construits cette phase (les noms/montants/dates réutilisent systématiquement ce qui est déjà établi ailleurs dans la maquette). Contraintes CSS strictes pour compatibilité Avalonia future : pas de gradient, pas de backdrop-filter, pas d'ombres multi-couches, poids de police par pas de 100, grille d'espacement 4px stricte.

| Catégorie | Écrans | Sourcing |
|---|---|---|
| Authentification (3) | `connexion`, `mot-de-passe-oublie`, `premiere-connexion` | UC-009, UC-010 |
| Tableaux de bord (2) | `tableau-de-bord` (admin), `tableau-de-bord-enseignant` | UC-025 ; enseignant par analogie, aucune UC dédiée |
| Utilisateurs et droits (3) | `utilisateurs`, `utilisateurs-nouveau`, `utilisateurs-fiche` | UC-011, F.1/F.3 |
| Paramètres (1, 5 onglets) | `parametres` (Général/Académique/Frais/Sécurité/Apparence) | UC-013, UC-014, UC-017 |
| Sécurité (1) | `journal-audit` (Appareils connectés = onglet de Paramètres) | UC-015, UC-016 |
| Référentiel pédagogique (9) | `classes`(+`-fiche`,`-nouveau`), `matieres`(+`-fiche`,`-nouveau`), `enseignants`(+`-fiche`,`-nouveau`) | UC-018, UC-020, UC-021 |
| Emploi du temps (2) | `emploi-du-temps`, `emploi-du-temps-enseignant` | Domaine 10, MUST HAVE étude, pas d'UC dédiée |
| Élèves/tuteurs (5) | `eleves`, `eleves-fiche`, `eleves-nouveau`, `carte-scolaire`, `certificat` | UC-001, UC-007, UC-008 ; certificat par analogie |
| Présences (1) | `presences` (appel + registre) | UC-004 |
| Notes/Bulletins (2) | `notes`, `bulletin` | UC-002, UC-003, UC-020 |
| Financière (2) | `finances`, `recu` | UC-005 |
| Documents (1) | `documents` | Domaine 19, couvert par UC-003/UC-005 |
| Statistiques (1) | `statistiques` | UC-025 / Domaine 22 |
| Examens (1) | `examens` | UC-023 |
| Portail parent/élève (2) | `portail-parent`, `portail-eleve` | UC-022 ; élève par analogie F.2 (pas d'UC dédiée) |
| États limites (1) | `etats` | Écran brief original (référence design, pas un écran produit) |

**Deux « shells » distincts, décision délibérée** : l'app-shell admin (sidebar complète, palette de commandes) sert Directeur/Secrétariat/Enseignant ; `portail-parent`/`portail-eleve` utilisent un **shell dédié minimal** (pas de sidebar administrative) — cohérent avec l'exigence source d'accès simple pour ce public à faible connectivité.

**UC sans écran dans le prototype** (backend/V2/hors périmètre du prototype actuel) : UC-006 (Stages), UC-012 (Provisionnement, suppose un établissement déjà créé), UC-019 (Filières V1 minimal — table `Filiere` existe, pas d'écran dédié), UC-024 (Notifications in-app — mentionné mais pas d'écran de centre de notifications).

---

## 8. Points encore ouverts (rien n'est implémenté)

Ces points ne sont traités nulle part dans les sources — à trancher avant de coder le schéma/l'écran correspondant :

⚠️ **Secteur (Public/Privé)** — absent de `Etablissement`. Le docx mentionne en passant (D.2, méthodologie terrain) une diversité « public/privé/**confessionnel/communautaire** » — donc peut-être plus que 2 valeurs. Si confirmé : une **table de référence** (`StatutEtablissement` ou similaire), cohérente avec la règle du schéma (listes métier extensibles = table de référence, jamais un enum), pas un simple champ à 2 valeurs. À trancher : combien de valeurs réellement ?

⚠️ **Collision de vocabulaire « Cycle »** — confirmée à l'intérieur même du docx : la prose des besoins (Parties B/C, ex. « cycles déclarés par l'établissement Primaire/Collège/Lycée ») utilise *Cycle* pour le niveau scolaire, alors que le schéma (Partie E, table `Cycle`) définit Primaire/**Général/Professionnel**. Les deux sens coexistent sans avoir été réconciliés. Recommandation : garder le sens du schéma (vraies FK) ; Collège/Lycée redevient un libellé déduit du nom du niveau, pas un champ stocké.

⚠️ **Grille tarifaire variable par Secteur × Cycle** — confirmé absent partout. `TypeFrais`/`PeriodeFrais`/`Echeancier` couvrent frais d'inscription et additionnels + tranches, mais rien ne fait varier `TypeFrais.montant_defaut` selon Secteur×Cycle d'une classe. Recommandation : petite table de portée (ex. `TypeFraisMontant`), style `EtablissementCycle`/`CoefficientMatiere`, plutôt que le vocabulaire `GrilleTarifaire`/`Tranche` du prototype HTML (valable comme référence UX, pas comme modèle de données).

⚠️ **`Tuteur` n'a pas de champ email dans le schéma** (`Tuteur` : `prenom`, `nom`, `lien_parente`, `telephone_principal`, `telephone_secondaire`, `est_payeur` — pas d'`email`), alors que le prototype UI affiche/saisit un email de tuteur (`eleves-fiche.html`, modal « Ajouter un tuteur »). Écart trouvé en compilant ce document, pas encore tranché : ajouter le champ (cohérent avec `Utilisateur.email`), ou confirmer que le contact tuteur reste téléphone-only et corriger le prototype.

**Étape suivante logique** (D.2, inchangée) : une fois ces points tranchés, scaffolding de `GenieSoft.Domain` directement à partir de `schema_geniesoft.dbml`, table par table.

---

## 9. Points à valider sur le terrain (D.1 — factuel, pas technique)

Sans impact sur le schéma mais à confirmer avant lancement commercial/déploiement pilote : intitulés exacts des ministères et responsables ; âge exact de la scolarité obligatoire (6-16 ou 7-15 ans selon sources) ; terme officiel post-réforme pour l'examen de fin de primaire (CEPE ou CFEPD) ; proportion réelle d'écoles équipées (ordinateur/Internet/smartphone direction) ; nomenclature exacte des séries de lycée général ; liste précise des filières professionnelles par établissement ; seuils de passage en classe supérieure et politique de redoublement (textes officiels en vigueur) ; référentiel de pondération théorie/pratique par filière professionnelle ; fréquence/gravité réelle des 15 problèmes recensés (étude, Bloc B.4) ; besoin spécifique zones d'insécurité ; traction réelle des concurrents nigériens (AskiaHub, SGS Niger).

**Prochaines étapes proposées par le docx (D.2)** : entretiens terrain (3-5 écoles pilotes, diversité géographique/statut/filière) ; maquettes d'écrans du périmètre MVP avant développement (✅ fait — voir §7) ; modèle de données précis (✅ fait — voir §4) ; choix de la stack technique (✅ fait — voir §1/§6) ; étude technique des intégrations mobile money avant la V2.
