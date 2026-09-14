using GenieSoft.Application.AutorisationsSortie.Commands.ChangerStatutAutorisationSortie;
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Moq;

namespace GenieSoft.Application.Tests.AutorisationsSortie;

public class ChangerStatutAutorisationSortieHandlerTests
{
    [Fact]
    public async Task Handle_change_le_statut_de_lautorisation()
    {
        var etablissementId = Guid.NewGuid();
        var autorisation = new AutorisationSortie(etablissementId, Guid.NewGuid(), DateTime.UtcNow, "Mme Diallo");
        var autorisations = new Mock<IAutorisationSortieRepository>();
        autorisations.Setup(a => a.ObtenirParIdAsync(autorisation.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(autorisation);
        var uow = new Mock<IUnitOfWork>();

        var handler = new ChangerStatutAutorisationSortieHandler(autorisations.Object, uow.Object);
        var commande = new ChangerStatutAutorisationSortieCommand(etablissementId, autorisation.Id, StatutAutorisationSortie.Approuvee);

        await handler.Handle(commande, CancellationToken.None);

        Assert.Equal(StatutAutorisationSortie.Approuvee, autorisation.Statut);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_refuse_si_autorisation_introuvable()
    {
        var etablissementId = Guid.NewGuid();
        var autorisations = new Mock<IAutorisationSortieRepository>();
        autorisations.Setup(a => a.ObtenirParIdAsync(It.IsAny<Guid>(), etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync((AutorisationSortie?)null);
        var uow = new Mock<IUnitOfWork>();

        var handler = new ChangerStatutAutorisationSortieHandler(autorisations.Object, uow.Object);
        var commande = new ChangerStatutAutorisationSortieCommand(etablissementId, Guid.NewGuid(), StatutAutorisationSortie.Approuvee);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(commande, CancellationToken.None));
    }
}
