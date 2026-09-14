using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.HistoriqueScolaire.Commands.CreerHistoriqueScolaire;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.HistoriqueScolaire;

public class CreerHistoriqueScolaireHandlerTests
{
    private static CreerHistoriqueScolaireHandler CreerHandler(
        Mock<IHistoriqueScolaireRepository> historiques, Mock<IEleveRepository> eleves, Mock<IUnitOfWork> uow, bool eleveTrouve = true)
    {
        eleves.Setup(r => r.ObtenirParIdAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(eleveTrouve ? new Eleve(Guid.NewGuid(), "MAT-001", "Fatima", "Souley", DateTime.UtcNow, Guid.NewGuid()) : null);

        return new CreerHistoriqueScolaireHandler(historiques.Object, eleves.Object, uow.Object);
    }

    [Fact]
    public async Task Handle_cree_un_historique_et_retourne_son_identifiant()
    {
        var historiques = new Mock<IHistoriqueScolaireRepository>();
        var eleves = new Mock<IEleveRepository>();
        var uow = new Mock<IUnitOfWork>();
        var handler = CreerHandler(historiques, eleves, uow);
        var commande = new CreerHistoriqueScolaireCommand(Guid.NewGuid(), Guid.NewGuid(), "2024-2025", "École X", "CM2", 14.5m, 3, "Admis");

        var id = await handler.Handle(commande, CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
        historiques.Verify(r => r.Ajouter(It.IsAny<Domain.Entities.HistoriqueScolaire>()), Times.Once);
    }

    [Fact]
    public async Task Handle_refuse_si_leleve_nappartient_pas_a_letablissement()
    {
        var historiques = new Mock<IHistoriqueScolaireRepository>();
        var eleves = new Mock<IEleveRepository>();
        var uow = new Mock<IUnitOfWork>();
        var handler = CreerHandler(historiques, eleves, uow, eleveTrouve: false);
        var commande = new CreerHistoriqueScolaireCommand(Guid.NewGuid(), Guid.NewGuid(), "2024-2025", "École X", "CM2", null, null, null);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(commande, CancellationToken.None));
        historiques.Verify(r => r.Ajouter(It.IsAny<Domain.Entities.HistoriqueScolaire>()), Times.Never);
    }
}
