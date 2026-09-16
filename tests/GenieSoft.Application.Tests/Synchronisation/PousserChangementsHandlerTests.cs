using System.Text.Json;
using GenieSoft.Application.Synchronisation.Commands.PousserChangements;
using GenieSoft.Contracts.Synchronisation;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Interfaces;
using Moq;

namespace GenieSoft.Application.Tests.Synchronisation;

public class PousserChangementsHandlerTests
{
    private static JsonElement VersJsonElement(object? valeur) => JsonSerializer.SerializeToElement(valeur);

    [Fact]
    public async Task Handle_cree_un_eleve_a_partir_d_un_changement_de_creation()
    {
        var etablissementId = Guid.NewGuid();
        var enregistrementId = Guid.NewGuid();
        var statutEleveId = Guid.NewGuid();
        var registre = new Mock<IRegistreEntitesSynchronisables>();
        var changementsServeur = new Mock<IChangementServeurRepository>();
        var journauxConflit = new Mock<IJournalConflitRepository>();
        var uow = new Mock<IUnitOfWork>();
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(DateTime.UtcNow);
        registre.Setup(r => r.ObtenirParIdAsync("eleve", enregistrementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((EntiteBase?)null);

        var changement = new ChangementEntrantDto(
            Guid.NewGuid(), "eleve", enregistrementId, "Creation",
            new Dictionary<string, JsonElement>
            {
                [nameof(GenieSoft.Domain.Entities.Eleve.NumeroMatricule)] = VersJsonElement("NE-LSA-2026-0999"),
                [nameof(GenieSoft.Domain.Entities.Eleve.Prenom)] = VersJsonElement("Test"),
                [nameof(GenieSoft.Domain.Entities.Eleve.Nom)] = VersJsonElement("Élève"),
                [nameof(GenieSoft.Domain.Entities.Eleve.DateNaissance)] = VersJsonElement(new DateTime(2012, 1, 1)),
                [nameof(GenieSoft.Domain.Entities.Eleve.StatutEleveId)] = VersJsonElement(statutEleveId),
                [nameof(GenieSoft.Domain.Entities.Eleve.Sexe)] = VersJsonElement((string?)null),
            },
            new Dictionary<string, DateTime>
            {
                [nameof(GenieSoft.Domain.Entities.Eleve.NumeroMatricule)] = DateTime.UtcNow,
                [nameof(GenieSoft.Domain.Entities.Eleve.Prenom)] = DateTime.UtcNow,
                [nameof(GenieSoft.Domain.Entities.Eleve.Nom)] = DateTime.UtcNow,
                [nameof(GenieSoft.Domain.Entities.Eleve.DateNaissance)] = DateTime.UtcNow,
                [nameof(GenieSoft.Domain.Entities.Eleve.StatutEleveId)] = DateTime.UtcNow,
            });

        var handler = new PousserChangementsHandler(registre.Object, changementsServeur.Object, journauxConflit.Object, uow.Object, horloge.Object);
        var commande = new PousserChangementsCommand(etablissementId, Guid.NewGuid(), [changement]);

        var resultats = await handler.Handle(commande, CancellationToken.None);

        Assert.Single(resultats);
        Assert.Equal("Applique", resultats[0].Statut);
        registre.Verify(r => r.Ajouter(It.Is<EntiteBase>(x => x is GenieSoft.Domain.Entities.Eleve && ((GenieSoft.Domain.Entities.Eleve)x).NumeroMatricule == "NE-LSA-2026-0999")), Times.Once);
        changementsServeur.Verify(c => c.Ajouter(It.IsAny<GenieSoft.Domain.Entities.ChangementServeur>()), Times.Once);
    }

    [Fact]
    public async Task Handle_ignore_un_changement_deja_applique_idempotence()
    {
        var etablissementId = Guid.NewGuid();
        var idChangementClient = Guid.NewGuid();
        var registre = new Mock<IRegistreEntitesSynchronisables>();
        var changementsServeur = new Mock<IChangementServeurRepository>();
        var journauxConflit = new Mock<IJournalConflitRepository>();
        var uow = new Mock<IUnitOfWork>();
        var horloge = new Mock<IDateTimeProvider>();
        changementsServeur.Setup(c => c.ExisteAvecIdChangementClientAsync(etablissementId, idChangementClient, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var changement = new ChangementEntrantDto(
            idChangementClient, "eleve", Guid.NewGuid(), "Creation",
            new Dictionary<string, JsonElement>(), new Dictionary<string, DateTime>());

        var handler = new PousserChangementsHandler(registre.Object, changementsServeur.Object, journauxConflit.Object, uow.Object, horloge.Object);
        var commande = new PousserChangementsCommand(etablissementId, Guid.NewGuid(), [changement]);

        var resultats = await handler.Handle(commande, CancellationToken.None);

        Assert.Equal("Applique", resultats[0].Statut);
        registre.Verify(r => r.Ajouter(It.IsAny<EntiteBase>()), Times.Never);
        changementsServeur.Verify(c => c.Ajouter(It.IsAny<GenieSoft.Domain.Entities.ChangementServeur>()), Times.Never);
    }

    [Fact]
    public async Task Handle_rejette_une_table_non_synchronisable()
    {
        var registre = new Mock<IRegistreEntitesSynchronisables>();
        var changementsServeur = new Mock<IChangementServeurRepository>();
        var journauxConflit = new Mock<IJournalConflitRepository>();
        var uow = new Mock<IUnitOfWork>();
        var horloge = new Mock<IDateTimeProvider>();

        var changement = new ChangementEntrantDto(
            Guid.NewGuid(), "classe", Guid.NewGuid(), "Creation",
            new Dictionary<string, JsonElement>(), new Dictionary<string, DateTime>());
        var handler = new PousserChangementsHandler(registre.Object, changementsServeur.Object, journauxConflit.Object, uow.Object, horloge.Object);
        var commande = new PousserChangementsCommand(Guid.NewGuid(), Guid.NewGuid(), [changement]);

        await Assert.ThrowsAsync<NotSupportedException>(() => handler.Handle(commande, CancellationToken.None));
    }
}
