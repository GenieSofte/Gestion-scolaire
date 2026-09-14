using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.IncidentsDisciplinaires.Commands.ChangerStatutIncidentDisciplinaire;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Moq;

namespace GenieSoft.Application.Tests.IncidentsDisciplinaires;

public class ChangerStatutIncidentDisciplinaireHandlerTests
{
    [Fact]
    public async Task Handle_change_le_statut_de_lincident()
    {
        var etablissementId = Guid.NewGuid();
        var incident = new IncidentDisciplinaire(etablissementId, Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow);
        var incidents = new Mock<IIncidentDisciplinaireRepository>();
        incidents.Setup(i => i.ObtenirParIdAsync(incident.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(incident);
        var uow = new Mock<IUnitOfWork>();

        var handler = new ChangerStatutIncidentDisciplinaireHandler(incidents.Object, uow.Object);
        var commande = new ChangerStatutIncidentDisciplinaireCommand(etablissementId, incident.Id, StatutIncident.Traite);

        await handler.Handle(commande, CancellationToken.None);

        Assert.Equal(StatutIncident.Traite, incident.Statut);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_refuse_si_incident_introuvable()
    {
        var etablissementId = Guid.NewGuid();
        var incidents = new Mock<IIncidentDisciplinaireRepository>();
        incidents.Setup(i => i.ObtenirParIdAsync(It.IsAny<Guid>(), etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync((IncidentDisciplinaire?)null);
        var uow = new Mock<IUnitOfWork>();

        var handler = new ChangerStatutIncidentDisciplinaireHandler(incidents.Object, uow.Object);
        var commande = new ChangerStatutIncidentDisciplinaireCommand(etablissementId, Guid.NewGuid(), StatutIncident.Traite);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(commande, CancellationToken.None));
    }
}
