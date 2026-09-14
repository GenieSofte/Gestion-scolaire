using GenieSoft.Application.AutorisationsSortie.Commands.CreerAutorisationSortie;
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;

namespace GenieSoft.Application.Tests.AutorisationsSortie;

public class CreerAutorisationSortieHandlerTests
{
    [Fact]
    public async Task Handle_cree_une_autorisation_et_retourne_son_identifiant()
    {
        var etablissementId = Guid.NewGuid();
        var autorisations = new Mock<IAutorisationSortieRepository>();
        var eleves = new Mock<IEleveRepository>();
        eleves.Setup(e => e.ObtenirParIdAsync(It.IsAny<Guid>(), etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Eleve(etablissementId, "M001", "Aïcha", "Moussa", DateTime.UtcNow.AddYears(-12), Guid.NewGuid()));
        var uow = new Mock<IUnitOfWork>();

        var handler = new CreerAutorisationSortieHandler(autorisations.Object, eleves.Object, uow.Object);
        var commande = new CreerAutorisationSortieCommand(etablissementId, Guid.NewGuid(), DateTime.UtcNow, "Mme Diallo",
            null, null, null, null, false, null);

        var id = await handler.Handle(commande, CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
        autorisations.Verify(a => a.Ajouter(It.IsAny<AutorisationSortie>()), Times.Once);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_refuse_si_eleve_introuvable()
    {
        var etablissementId = Guid.NewGuid();
        var autorisations = new Mock<IAutorisationSortieRepository>();
        var eleves = new Mock<IEleveRepository>();
        eleves.Setup(e => e.ObtenirParIdAsync(It.IsAny<Guid>(), etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync((Eleve?)null);
        var uow = new Mock<IUnitOfWork>();

        var handler = new CreerAutorisationSortieHandler(autorisations.Object, eleves.Object, uow.Object);
        var commande = new CreerAutorisationSortieCommand(etablissementId, Guid.NewGuid(), DateTime.UtcNow, "Mme Diallo",
            null, null, null, null, false, null);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(commande, CancellationToken.None));
    }
}
