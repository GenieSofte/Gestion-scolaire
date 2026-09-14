using GenieSoft.Application.AlertesAbsence.Commands.CreerAlerteAbsence;
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Moq;

namespace GenieSoft.Application.Tests.AlertesAbsence;

public class CreerAlerteAbsenceHandlerTests
{
    [Fact]
    public async Task Handle_cree_une_alerte_et_retourne_son_identifiant()
    {
        var etablissementId = Guid.NewGuid();
        var alertes = new Mock<IAlerteAbsenceRepository>();
        var eleves = new Mock<IEleveRepository>();
        eleves.Setup(e => e.ObtenirParIdAsync(It.IsAny<Guid>(), etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Eleve(etablissementId, "M001", "Aïcha", "Moussa", DateTime.UtcNow.AddYears(-12), Guid.NewGuid()));
        var uow = new Mock<IUnitOfWork>();

        var handler = new CreerAlerteAbsenceHandler(alertes.Object, eleves.Object, uow.Object);
        var commande = new CreerAlerteAbsenceCommand(etablissementId, Guid.NewGuid(), TypeAlerte.AbsencesRepetees, 3, "3 absences");

        var id = await handler.Handle(commande, CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
        alertes.Verify(a => a.Ajouter(It.IsAny<AlerteAbsence>()), Times.Once);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_refuse_si_eleve_introuvable()
    {
        var etablissementId = Guid.NewGuid();
        var alertes = new Mock<IAlerteAbsenceRepository>();
        var eleves = new Mock<IEleveRepository>();
        eleves.Setup(e => e.ObtenirParIdAsync(It.IsAny<Guid>(), etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync((Eleve?)null);
        var uow = new Mock<IUnitOfWork>();

        var handler = new CreerAlerteAbsenceHandler(alertes.Object, eleves.Object, uow.Object);
        var commande = new CreerAlerteAbsenceCommand(etablissementId, Guid.NewGuid(), TypeAlerte.Decrochage, null, null);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(commande, CancellationToken.None));
    }
}
