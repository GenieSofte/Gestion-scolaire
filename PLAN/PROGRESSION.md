# PROGRESSION — Phase 2 (implémentation en boucle autonome)

> Tenu à jour après chaque module/lot, conformément au §7.1 de `PROMPT_Gestion_Scolaire.md`.
> Permet de reprendre exactement où la boucle s'est arrêtée si la session est interrompue.
> Branche de travail : `integration/fusion-2026-09-22`.

**Validation de la Phase 1** : reçue le 2026-10-19 (« oui je valide »), sans ajustement sur le contenu de `PLAN/RECOMMANDATIONS.md`.

---

## Point 3.2 — Matrice des autorisations : généraliser GardeDroits aux services locaux

Travail découpé en lots par domaine (patron mécanique mais volumineux — ~17 services + la revalidation serveur au push générique). Voir les plans détaillés dans `docs/superpowers/plans/`.

### Lot 1 — Finances (Échéanciers, Dépenses, Catégories de dépense, Modes de paiement) — ✅ Terminé (2026-10-19)

**Plan** : `docs/superpowers/plans/2026-10-19-gardedroits-services-locaux-lot1-finances.md`

**Fait** :
- `CodesPermission.cs` : ajout de `EcheancierModifier`, `DepenseCreer`, `DepenseAnnuler`, `CategorieDepenseCreer`, `CategorieDepenseArchiver`, `ModePaiementCreer`, `ModePaiementArchiver` (codes copiés des `[RequierPermission]` déjà posés côté serveur).
- `ServiceEcheanciersLocal`, `ServiceDepensesLocal`, `ServiceCategoriesDepenseLocal`, `ServiceModesPaiementLocal` : `GardeDroits.Exiger(...)` posé en première ligne de chacune des 8 méthodes mutantes (Créer/Modifier/Archiver/Annuler), avant toute ouverture de contexte SQLite.
- 8 nouveaux tests « sans la permission → refus » (un par méthode), dans 4 nouveaux fichiers sous `src/GenieSoft.Client/GenieSoft.Client.Tests/Services/`.

**Tests** : suite complète `GenieSoft.Client.Tests` verte — 2063/2064 (1 ignoré, pré-existant, sans rapport) — aucune régression.

**Commits** (branche `integration/fusion-2026-09-22`) :
- `c654485` — constantes CodesPermission
- `578e946` — ServiceEcheanciersLocal
- `cef6d3b` — ServiceDepensesLocal
- `5681b9b` — ServiceCategoriesDepenseLocal
- `8be300a` — ServiceModesPaiementLocal
- `63b507d` — docs : plan d'implémentation du lot

**Écarts par rapport au plan validé** : aucun.

**Non poussé vers `origin`** : décision explicite de l'utilisateur (2026-10-19) de rester en local pour l'instant — la branche `integration/fusion-2026-09-22` locale est en avance de ~49 commits sur `origin/integration/fusion-2026-09-22` (sous-projet 1 sécurité + le correctif de régression de fusion du 2026-10-19 + ce lot).

### Lot 2 — Classes, Matières, Stages — ✅ Terminé (2026-10-19)

**Plan** : `docs/superpowers/plans/2026-10-19-gardedroits-services-locaux-lot2-classes-matieres-stages.md`

**Fait** :
- `CodesPermission.cs` : ajout de `ClasseCreer`, `ClasseModifier`, `MatiereCreer`, `MatiereModifier`, `MatiereArchiver`, `StageCreer`, `StageModifier`, `StageArchiver`.
- `GardeDroits.Exiger(...)` posé en première ligne des 8 méthodes mutantes de `ServiceClassesLocal`, `ServiceMatieresLocal`, `ServiceStagesLocal`.
- 8 nouveaux tests « sans la permission → refus ».
- **Hors périmètre, documenté explicitement** : `Classe` n'a pas de garde `Archiver` (aucune commande Archiver/Réactiver n'existe pour cette entité — Point 7.5 de l'audit, nécessite une commande Application/Api dédiée avant de pouvoir poser un garde client).

**Tests** : suite complète `GenieSoft.Client.Tests` verte — 2071/2072 (1 ignoré, sans rapport).

**Commits** : `48a765e` (constantes), `958edaf` (Classes), `5506087` (Matières), `c47ff8b` (Stages), `5d2dc2e` (plan).

**Écarts** : aucun.

### Lot 3 — Emploi du temps (`ServiceCreneauxEdtLocal`) — ✅ Terminé (2026-10-19)

**Bug serveur découvert et corrigé en préalable** : la permission `creneau_edt.archiver` était référencée par `[RequierPermission(...)]` sur `CreneauxEdtController` depuis sa création, mais n'avait **aucune entrée seedée** dans `PermissionConfiguration.cs`/`RolePermissionConfiguration.cs` — elle n'était accordée à AUCUN rôle, pas même Administrateur. Archiver un créneau était donc déjà impossible pour tout le monde côté Api, silencieusement. Corrigé : permission ajoutée (id `...164`) et accordée à Administrateur (**en dernière position** du tableau — jamais insérée au milieu, car l'index de chaque élément dérive le Guid de sa ligne `role_permission`, un insert au milieu aurait décalé tous les index suivants et régénéré leurs Guids). Migration générée deux fois (`dotnet ef migrations add AjoutPermissionArchiverCreneauEdt`, Infrastructure/Postgres + Client.Data/SQLite), patron déjà suivi par `AjoutPermissionArchiverModePaiement`.

**Fait ensuite** : 3 constantes `CodesPermission` (`CreneauEdtCreer/Modifier/Archiver`), `GardeDroits.Exiger` sur les 3 méthodes mutantes de `ServiceCreneauxEdtLocal`, 3 nouveaux tests, 4 assertions de comptage de migrations EF locales remontées de 16 à 17.

**Tests** : `GenieSoft.Client.Tests` 2074/2075 (1 ignoré), `GenieSoft.Infrastructure.Tests` 55/55, `GenieSoft.Persistence.Commun.Tests` 6/6, `GenieSoft.Client.Data.Tests` (classe migrations) 8/8 — tout vert.

**Commits** : `3811eda` (permission + migrations), `e420b9c` (test de comptage), `ac6240d` (garde client).

**Écarts** : aucun par rapport à l'intention initiale ; le bug serveur découvert n'était pas anticipé dans l'audit mais devait être corrigé pour que le lot ait un sens (sinon le garde client aurait empêché n'importe qui, y compris l'Administrateur, d'archiver un créneau — pire que l'absence actuelle de garde).

### Lots restants (Point 3.2) — ⏳ À faire, dans cet ordre

### Lot 4 — Coefficients matière, Affectations enseignant, Documents générés, Inscriptions — ✅ Terminé (2026-10-19)

**Fait** : 5 constantes `CodesPermission`, `GardeDroits.Exiger` sur les 5 méthodes mutantes (1 par service, sauf Documents générés qui en a 2 : Créer + Supprimer). 5 nouveaux tests.

**Tests** : `GenieSoft.Client.Tests` 2079/2080 (1 ignoré) — aucune régression.

**Commits** : `5d9f6b3` (constantes), `14a1a4b` (CoefficientsMatiere), `76b6269` (AffectationsEnseignants), `fe8afd5` (DocumentsGeneres), `1e62b85` (Inscriptions).

**Écarts** : aucun.

### Lot 5 — Bulletins, Sessions d'examen — ✅ Terminé (2026-10-19)

**Fait** : `BulletinPublier` (constante manquante — `GenererBulletinsAsync` reste délibérément HTTP, documenté dans le code, hors périmètre). `SessionExamenCreer/Transmettre/Convoquer`, `CandidatExamenEnregistrerResultat` : 4 constantes, `GardeDroits.Exiger` sur les 4 méthodes mutantes de `ServiceSessionsExamenLocal`. 5 nouveaux tests.

**Tests** : `GenieSoft.Client.Tests` 2084/2085 (1 ignoré) — aucune régression.

**Commits** : `ae16612` (constantes), `7b2f673` (Bulletins), `57cfb2d` (SessionsExamen).

**Écarts** : aucun.

**Point 3.2 — tous les services locaux listés par l'audit sont désormais traités (lots 1 à 5).** Reste le lot 6 (revalidation serveur, voir ci-dessous) pour fermer complètement la faille.

### Lot restant (Point 3.2)

- **Lot 6** — Revalidation serveur au push générique (`PousserChangementsHandler`) : injecter `ICurrentUserService`, construire la table de correspondance `(NomTable, TypeOperation) → code permission`, décider du mécanisme de refus (nouvelle exception → 403, ou `DomainException` existante → 400). C'est ce lot qui ferme réellement la faille pour un client qui contournerait le garde côté poste (modifié/recompilé) — les lots 1-5 protègent l'UI officielle mais pas un appel direct à `POST /api/sync/push`.

---

## Autres points de l'audit (Points 1, 2, 4-14, mécanismes transverses)

⏳ Pas encore commencés — l'ordre d'implémentation validé est celui de `PLAN/RECOMMANDATIONS.md` (section « Ordre d'implémentation justifié ») : Point 3.2 (en cours) → Point 4 (bloqué sur la question factuelle Q4 : motifs de quarantaine) → Point 3.1 → mécanismes transverses Archiver/Réactiver et Historique → Point 1 → Points 10/7 → Point 8 → Point 11 → Point 5 → Point 9 → Point 6 → Point 12 → Point 13 → Point 2 → Point 14.

## Blocages en attente de réponse utilisateur

- **Q3** (Point 3.1) : en ligne/hors-ligne au moment du bug de connexion + identifiant exact saisi.
- **Q4** (Point 4) : motifs des anomalies de quarantaine (5-10 exemples + tables concernées).
- **Q5** (Point 5.1) : comportement exact observé à l'archivage d'un élève.
- **Q6** (signalé en cours d'audit) : rôle exact du compte « surveillant », message d'erreur exact de synchronisation, en ligne/hors-ligne.

Aucune de ces questions ne bloque le Point 3.2 (lots 1 et suivants) ni les mécanismes transverses — la boucle continue sur ces chantiers en attendant les réponses.
