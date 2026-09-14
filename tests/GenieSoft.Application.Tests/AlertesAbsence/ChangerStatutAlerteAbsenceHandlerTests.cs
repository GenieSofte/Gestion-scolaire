using GenieSoft.Application.AlertesAbsence.Commands.ChangerStatutAlerteAbsence;
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Moq;

namespace GenieSoft.Application.Tests.AlertesAbsence;

public class ChangerStatutAlerteAbsenceHandlerTests
{
    [Fact]
    public async Task Handle_change_le_statut_de_lalerte()
    {
        var etablissementId = Guid.NewGuid();
        var alerte = new AlerteAbsence(etablissementId, Guid.NewGuid(), TypeAlerte.AbsencesRepetees);
        var alertes = new Mock<IAlerteAbsenceRepository>();
        alertes.Setup(a => a.ObtenirParIdAsync(alerte.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(alerte);
        var uow = new Mock<IUnitOfWork>();

        var handler = new ChangerStatutAlerteAbsenceHandler(alertes.Object, uow.Object);
        var commande = new ChangerStatutAlerteAbsenceCommand(etablissementId, alerte.Id, StatutAlerte.Traitee);

        await handler.Handle(commande, CancellationToken.None);

        Assert.Equal(StatutAlerte.Traitee, alerte.Statut);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_refuse_si_alerte_introuvable()
    {
        var etablissementId = Guid.NewGuid();
        var alertes = new Mock<IAlerteAbsenceRepository>();
        alertes.Setup(a => a.ObtenirParIdAsync(It.IsAny<Guid>(), etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync((AlerteAbsence?)null);
        var uow = new Mock<IUnitOfWork>();

        var handler = new ChangerStatutAlerteAbsenceHandler(alertes.Object, uow.Object);
        var commande = new ChangerStatutAlerteAbsenceCommand(etablissementId, Guid.NewGuid(), StatutAlerte.Traitee);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(commande, CancellationToken.None));
    }
}
