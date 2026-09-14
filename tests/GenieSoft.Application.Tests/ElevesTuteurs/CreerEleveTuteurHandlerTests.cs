using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.ElevesTuteurs.Commands.CreerEleveTuteur;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.ElevesTuteurs;

public class CreerEleveTuteurHandlerTests
{
    private static CreerEleveTuteurHandler CreerHandler(
        Mock<IEleveTuteurRepository> eleveTuteurs, Mock<IEleveRepository> eleves, Mock<ITuteurRepository> tuteurs, Mock<IUnitOfWork> uow,
        bool eleveTrouve = true, bool tuteurTrouve = true)
    {
        eleves.Setup(r => r.ObtenirParIdAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(eleveTrouve ? new Eleve(Guid.NewGuid(), "MAT-001", "Fatima", "Souley", DateTime.UtcNow, Guid.NewGuid()) : null);
        tuteurs.Setup(r => r.ObtenirParIdAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(tuteurTrouve ? new Tuteur(Guid.NewGuid(), "Amadou", "Souley", "90112233") : null);

        return new CreerEleveTuteurHandler(eleveTuteurs.Object, eleves.Object, tuteurs.Object, uow.Object);
    }

    [Fact]
    public async Task Handle_cree_une_liaison_et_retourne_son_identifiant()
    {
        var eleveTuteurs = new Mock<IEleveTuteurRepository>();
        var eleves = new Mock<IEleveRepository>();
        var tuteurs = new Mock<ITuteurRepository>();
        var uow = new Mock<IUnitOfWork>();
        var handler = CreerHandler(eleveTuteurs, eleves, tuteurs, uow);
        var commande = new CreerEleveTuteurCommand(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), true, 1);

        var id = await handler.Handle(commande, CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
        eleveTuteurs.Verify(r => r.Ajouter(It.IsAny<EleveTuteur>()), Times.Once);
    }

    [Fact]
    public async Task Handle_refuse_si_leleve_nappartient_pas_a_letablissement()
    {
        var eleveTuteurs = new Mock<IEleveTuteurRepository>();
        var eleves = new Mock<IEleveRepository>();
        var tuteurs = new Mock<ITuteurRepository>();
        var uow = new Mock<IUnitOfWork>();
        var handler = CreerHandler(eleveTuteurs, eleves, tuteurs, uow, eleveTrouve: false);
        var commande = new CreerEleveTuteurCommand(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), false, null);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(commande, CancellationToken.None));
        eleveTuteurs.Verify(r => r.Ajouter(It.IsAny<EleveTuteur>()), Times.Never);
    }

    [Fact]
    public async Task Handle_refuse_si_le_tuteur_nappartient_pas_a_letablissement()
    {
        var eleveTuteurs = new Mock<IEleveTuteurRepository>();
        var eleves = new Mock<IEleveRepository>();
        var tuteurs = new Mock<ITuteurRepository>();
        var uow = new Mock<IUnitOfWork>();
        var handler = CreerHandler(eleveTuteurs, eleves, tuteurs, uow, tuteurTrouve: false);
        var commande = new CreerEleveTuteurCommand(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), false, null);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(commande, CancellationToken.None));
        eleveTuteurs.Verify(r => r.Ajouter(It.IsAny<EleveTuteur>()), Times.Never);
    }
}
