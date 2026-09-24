# Rendre résistants au hors-ligne : Emploi du temps, Stages, Paramètres, Examens

## Contexte

Après la fusion du lot "robustesse synchro/base locale/serveur" avec le
travail du collègue (EDT, Stages, Paramètres, lecture du journal d'audit,
Documents, navigation Utilisateurs→Fiche), quatre écrans fonctionnent avec
de vraies données mais **uniquement en HTTP direct** : une coupure réseau
les rend inutilisables. C'est le trou principal identifié dans
`RAPPORT.md` (sections 8.1/8.2/13.1), vérifié dans le code par les deux
parties (collègue et cette session) : aucun de ces domaines n'a de
repository local, et trois d'entre eux (Stages, Examens, une partie de
Paramètres) ne sont même pas dans le registre de synchro
`EntitesSynchronisables`.

Ce document couvre uniquement la couche données/moteur de synchro
(Domain/Application/Infrastructure/Persistence.Commun/Client.Data) et le
câblage des services client (`Client/Services/*Local.cs`) — jamais les
ViewModels/Views/Controls, qui restent la zone du collègue. Une fois
chaque service livré, le recâblage du ViewModel correspondant (échanger la
version HTTP contre la version Local dans son constructeur) est un
changement d'une ligne côté collègue, hors périmètre de ce lot.

## État réel vérifié dans le code (pas supposé)

Le registre `EntitesSynchronisables` (`src/GenieSoft.Domain/Common/`) et
l'emplacement des configurations EF (`Persistence.Commun` = partagée avec
le client local, `Infrastructure` seul = serveur uniquement) donnent trois
groupes bien distincts :

**Groupe A — déjà synchronisées, configuration déjà partagée. Reste
seulement à écrire le repository local + le service.**
`Filiere`, `TypeFiliere`, `TypeFrais`, `PeriodeFrais`, `Appareil`,
`EtablissementCycleActif`, `CreneauEdt` (7 entités).

**Groupe B — configuration déjà dans `Persistence.Commun`, mais pas
encore dans le registre de synchro. Reste : ajout au registre + migration
EF + repository local + service.**
`EtablissementTypeEnseignementActif` (1 entité) — état intermédiaire
laissé par une session précédente, jamais terminé.

**Groupe C — configuration encore dans `Infrastructure` uniquement. Reste :
déplacement de la configuration vers `Persistence.Commun` + ajout au
registre + migration EF + repository local + service — le patron complet
déjà appliqué 44 fois lors du "sous-projet 2".**
`GrilleTarifaire`, `Etablissement`, `SessionExamen`, `CandidatExamen`,
`Stage` (5 entités).

Cette répartition remplace l'hypothèse initiale ("Paramètres = juste des
repositories, Examens = le seul qui a besoin d'un mini-lot registre") :
en réalité, Paramètres a lui aussi 3 entités du groupe C
(`GrilleTarifaire`, `Etablissement`, `EtablissementTypeEnseignementActif`
techniquement groupe B) qui ont besoin du même travail que les entités
d'Examens.

## Découpage en 4 sous-projets, dans cet ordre

L'ordre suit le coût réel (nombre d'entités en groupe B/C), pas
l'ordre historique du rapport du collègue :

1. **Emploi du temps** — 1 entité, groupe A (`CreneauEdt`). Le moins
   cher : juste `LocalCreneauEdtRepository` + `ServiceCreneauxEdtLocal`.
2. **Stages** — 1 entité neuve en groupe C (`Stage`, décision confirmée :
   rejoint la synchro complète, pas la convention "suppression logique
   seule"), plus 5 dépendances déjà en groupe A (élève, classe, année
   scolaire, enseignant — déjà locales depuis les lots 3a/3b, rien à
   refaire). `LocalStageRepository` + `ServiceStagesLocal`.
3. **Paramètres** — 6 entités en groupe A (repository + service
   seulement), 1 en groupe B (`EtablissementTypeEnseignementActif`), 2 en
   groupe C (`GrilleTarifaire`, `Etablissement`). `Etablissement` est un
   cas particulier : une seule ligne par établissement (pas de liste), le
   repository expose un accès direct par id plutôt qu'une recherche.
4. **Examens** — 2 entités neuves en groupe C (`SessionExamen`,
   `CandidatExamen`), le plus cher en migration (deux entités liées par
   une relation maître-détail à généraliser en même temps, comme
   `Paiement`/`Recu` au sous-projet 2 lot 4).

## Testing

Même discipline que tout le reste du projet : TDD par repository/service,
une preuve de synchro bout-en-bout par entité qui rejoint réellement le
registre (groupes B et C : `EtablissementTypeEnseignementActif`,
`GrilleTarifaire`, `Etablissement`, `Stage`, `SessionExamen`,
`CandidatExamen` — 6 preuves), pas nécessaire pour le groupe A où la
synchro générique est déjà démontrée par les preuves existantes des lots
précédents. Suite `dotnet test` filtrée par domaine à chaque tâche, jamais
la suite complète sauf régression finale sur `Domain.Tests`/
`Application.Tests` (rapides, sans Docker) et un run ciblé de
`Client.Data.Tests`/`Client.Tests` en fin de plan.

## Hors périmètre (rappel)

Navigation paramétrée, conteneur d'injection de dépendances côté client,
chiffrement SQLite (SQLCipher), découpage de `ParametresViewModel`,
indicateur hors-ligne, pagination `/api/sync/pull`, réactivation des clés
étrangères SQLite — chantiers séparés déjà identifiés dans `RAPPORT.md`
sections 9.3/10, non traités ici.

## Contraintes globales (héritées du reste du projet)

- Nommage français partout, TDD, un commit par tâche.
- Ne jamais toucher `src/GenieSoft.Client/GenieSoft.Client/ViewModels/`,
  `Views/`, `Controls/` — zone du collègue.
- `Client/Services/*Local.cs` : dans mon périmètre (décision confirmée,
  cohérent avec l'historique du projet).
- Lancer uniquement les tests filtrés pertinents à chaque tâche.
- Une seule migration EF par entité qui en a besoin, additive.
- Suivre le patron `Local<Entité>Repository` / `Service<Entité>Local` déjà
  établi, sans réinventer.
