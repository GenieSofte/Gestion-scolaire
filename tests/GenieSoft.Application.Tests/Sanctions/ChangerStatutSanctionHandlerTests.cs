using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Sanctions.Commands.ChangerStatutSanction;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Moq;

namespace GenieSoft.Application.Tests.Sanctions;

public class ChangerStatutSanctionHandlerTests
{
    [Fact]
    public async Task Handle_change_le_statut_vers_validee_et_renseigne_valide_par()
    {
        var etablissementId = Guid.NewGuid();
        var sanction = new Sanction(etablissementId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var sanctions = new Mock<ISanctionRepository>();
        sanctions.Setup(s => s.ObtenirParIdAsync(sanction.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(sanction);
        var uow = new Mock<IUnitOfWork>();

        var handler = new ChangerStatutSanctionHandler(sanctions.Object, uow.Object);
        var validePar = Guid.NewGuid();
        var commande = new ChangerStatutSanctionCommand(etablissementId, sanction.Id, StatutSanction.Validee, validePar, null);

        await handler.Handle(commande, CancellationToken.None);

        Assert.Equal(StatutSanction.Validee, sanction.Statut);
        Assert.Equal(validePar, sanction.ValidePar);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_refuse_si_sanction_introuvable()
    {
        var etablissementId = Guid.NewGuid();
        var sanctions = new Mock<ISanctionRepository>();
        sanctions.Setup(s => s.ObtenirParIdAsync(It.IsAny<Guid>(), etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync((Sanction?)null);
        var uow = new Mock<IUnitOfWork>();

        var handler = new ChangerStatutSanctionHandler(sanctions.Object, uow.Object);
        var commande = new ChangerStatutSanctionCommand(etablissementId, Guid.NewGuid(), StatutSanction.Validee, null, null);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(commande, CancellationToken.None));
    }
}
