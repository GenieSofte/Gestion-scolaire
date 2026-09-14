using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.JournauxSynchronisation.Commands.EchouerSynchronisation;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.JournauxSynchronisation;

public class EchouerSynchronisationHandlerTests
{
    [Fact]
    public async Task Handle_marque_le_journal_en_echec()
    {
        var etablissementId = Guid.NewGuid();
        var journal = new JournalSynchronisation(etablissementId, Guid.NewGuid(), DateTime.UtcNow);
        var journaux = new Mock<IJournalSynchronisationRepository>();
        var uow = new Mock<IUnitOfWork>();
        journaux.Setup(j => j.ObtenirParIdAsync(journal.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(journal);

        var handler = new EchouerSynchronisationHandler(journaux.Object, uow.Object);
        var commande = new EchouerSynchronisationCommand(etablissementId, journal.Id);

        await handler.Handle(commande, CancellationToken.None);

        Assert.Equal(StatutSynchronisation.Echouee, journal.Statut);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_refuse_si_journal_introuvable()
    {
        var journaux = new Mock<IJournalSynchronisationRepository>();
        var uow = new Mock<IUnitOfWork>();
        var handler = new EchouerSynchronisationHandler(journaux.Object, uow.Object);
        var commande = new EchouerSynchronisationCommand(Guid.NewGuid(), Guid.NewGuid());

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(commande, CancellationToken.None));
    }
}
