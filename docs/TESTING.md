# TESTING.md

> Document fixe. Rempli le 2026-11-04 à partir des projets de test réels et des pratiques suivies pendant le développement.

## Philosophie de test
- **La logique critique est testée systématiquement** : règles métier, calculs (moyennes, rangs, montants), droits et périmètres, synchronisation, sécurité (connexion, jetons, clés).
- **Tout bug corrigé reçoit un test** qui reproduit d'abord le défaut (régression).
- Pas de test pour du code trivial (accesseurs, simple transfert de données) : KISS.
- Un test vérifie un **comportement** et porte un nom en français qui le décrit (`Un_enseignant_ne_recoit_que_les_evaluations_de_ses_classes`).

## Types de tests utilisés
- **Unitaires** : Domaine (règles pures, `MoteurBulletin`), Application (handlers avec dépendances simulées), ViewModels du poste.
- **Intégration** : dépôts EF et Api HTTP sur un **vrai Postgres** jetable (Testcontainers) ; base SQLite chiffrée réelle pour le moteur de synchronisation du poste ; dashboard sur le schéma réel.
- **End-to-end** : vues Avalonia en mode *headless* (`Avalonia.Headless.XUnit`) qui pilotent un écran complet ; tests de bout en bout de la synchronisation (push puis pull entre deux écoles). Pas de test E2E automatisé sur l'installateur Windows (vérifié à la main).

## Outils
- **Framework** : xUnit (v2 côté serveur et dashboard, xUnit v3 côté poste).
- **Assertions** : `Assert` d'xUnit.
- **Mocks** : Moq 4.20.72 ; faux dépôts écrits à la main pour le poste (`FakeEleveRepository`…).
- **Infrastructure** : Testcontainers.PostgreSql 4.16.0, `WebApplicationFactory` (Microsoft.AspNetCore.Mvc.Testing), Avalonia.Headless.
- **Couverture** : coverlet.collector.

## Couverture minimale attendue
- **Logique métier** (Domaine, handlers, droits, synchronisation) : **tous les cas nominaux et d'erreur principaux** ; objectif 80 % de lignes ou plus.
- **Utilitaires purs** (calculs, formatage, CSV, chemins) : 90 % ou plus.
- **Composants UI** : chaque écran a au moins un test de ViewModel (chargement, action réussie, action refusée, message affiché) ; vues headless pour les parcours sensibles.

Volume actuel (attributs de test comptés le 2026-11-04 ; une `[Theory]` compte pour 1) :

| Projet | Tests |
|---|---|
| GenieSoft.Domain.Tests | ≈ 1 036 (1 222 exécutions) |
| GenieSoft.Application.Tests | ≈ 715 (816 exécutions) |
| GenieSoft.Api.Tests | ≈ 130 |
| GenieSoft.Infrastructure.Tests | ≈ 60 |
| GenieSoft.Persistence.Commun.Tests | 6 |
| GenieSoft.Client.Tests | ≈ 2 572 |
| GenieSoft.Client.Data.Tests | ≈ 237 |
| DashboardControle.Web.Tests | ≈ 61 (77 exécutions) |

## Quand écrire les tests
- **En même temps que le code**, jamais « plus tard » : test d'abord quand c'est un bug, test juste après quand c'est une fonctionnalité.
- Avant chaque commit : compiler et lancer **toute la suite concernée** (pas seulement le nouveau test).
- Tests Api : les lancer **classe par classe** (`--filter "FullyQualifiedName~<Classe>"`). Lancées toutes ensemble sur une machine lente, plusieurs classes échouent en 1 ms (le conteneur Postgres ne démarre pas à temps), alors qu'elles passent seules.
- Docker doit tourner pour les tests Api, Infrastructure et dashboard.

## Definition of Done
Une fonctionnalité est "terminée" seulement si :
- Le code fonctionne pour le cas nominal
- Les tests unitaires/intégration associés passent
- Les cas d'erreur principaux sont gérés et testés
- La documentation (DOCUMENTATION.md) est mise à jour
- Le code respecte CONVENTIONS.md

Critères propres à ce projet (repris de `PROMPT_Gestion_Scolaire.md` §7.2) :
- La compilation passe, sans nouvel avertissement.
- Les migrations SQLite fonctionnent sur une base existante, sans perte de données.
- La synchronisation fonctionne et **aucune nouvelle anomalie** n'apparaît en quarantaine.
- Les permissions par rôle sont respectées, **côté serveur** compris.
- Chaque action a un message de succès et un message d'échec personnalisés, sans aucun message technique.
- L'interface est vérifiée sur plusieurs tailles d'écran.
- `PLAN/PROGRESSION.md`, `RAPPORT.md` et `docs/PROGRESS.md` sont mis à jour.

## Cas à toujours tester
- Entrée vide ou manquante
- Valeur invalide (type incorrect, hors limites)
- Échec réseau / timeout d'API externe
- Utilisateur non authentifié / non autorisé
- Cas limite numérique (zéro, négatif, très grand nombre)

Propres à ce projet :
- **Isolement des écoles** : une école ne lit ni ne modifie jamais une fiche d'une autre école (réponse identique à « introuvable »).
- **Périmètre enseignant** : un enseignant ne voit ni n'écrit hors de ses classes et matières.
- **Hors ligne** : l'action marche sans serveur, puis se synchronise sans doublon ni rejet.
- **Rejeu** : envoyer deux fois le même changement ne crée rien de plus (idempotence).
- **Archivage** : archiver puis réactiver restaure l'état ; rien n'est supprimé physiquement.

## Exemple de test type
Handler Application avec dépendances simulées (modèle réel : `tests/GenieSoft.Application.Tests/Synchronisation/TirerChangementsHandlerTests.cs`) :

```csharp
[Fact]
public async Task La_signature_et_les_photos_ne_descendent_que_vers_qui_peut_les_utiliser()
{
    // Arrange : deux changements serveur, une table sensible chacun.
    var etablissementId = Guid.NewGuid();
    var lot = new List<ChangementServeur>
    {
        new(etablissementId, "visuelofficiel", Guid.NewGuid(), "Creation", Guid.NewGuid(), DateTime.UtcNow),
        new(etablissementId, "photoeleve", Guid.NewGuid(), "Creation", Guid.NewGuid(), DateTime.UtcNow),
    };
    var changementsServeur = new Mock<IChangementServeurRepository>();
    changementsServeur.Setup(r => r.ObtenirDepuisAsync(etablissementId, 0, It.IsAny<int>(), It.IsAny<CancellationToken>()))
        .ReturnsAsync(lot);
    var registre = new Mock<IRegistreEntitesSynchronisables>();
    registre.Setup(r => r.ObtenirParIdAsync(It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
        .ReturnsAsync((string _, Guid _, CancellationToken _) => CreerEleveFactice(etablissementId));
    var handler = new TirerChangementsHandler(changementsServeur.Object, registre.Object);

    // Act : un compte sans droit, un compte avec droit.
    var comptable = await handler.Handle(
        new TirerChangementsQuery(etablissementId, 0, ["paiement.consulter"], Guid.NewGuid()), CancellationToken.None);
    var secretariat = await handler.Handle(
        new TirerChangementsQuery(etablissementId, 0, ["eleve.consulter", "bulletin.consulter"], Guid.NewGuid()), CancellationToken.None);

    // Assert : le refus et l'accès sont tous deux vérifiés.
    Assert.Empty(comptable.Changements);
    Assert.Equal(2, secretariat.Changements.Count);
}
```

Commandes :
```bash
dotnet test tests/GenieSoft.Application.Tests
dotnet test tests/GenieSoft.Api.Tests --filter "FullyQualifiedName~SyncIsolementEcolesTests"   # Docker requis
dotnet test src/GenieSoft.Client/GenieSoft.Client.Tests --filter "FullyQualifiedName~Connexion"
```
