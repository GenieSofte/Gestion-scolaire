using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Presences.Commands.JustifierPresence;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Moq;

namespace GenieSoft.Application.Tests.Presences;

public class JustifierPresenceHandlerTests
{
    [Fact]
    public async Task Handle_justifie_une_presence_existante()
    {
        var etablissementId = Guid.NewGuid();
        var presence = new Presence(etablissementId, Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow, StatutPresence.Absent);
        var presences = new Mock<IPresenceRepository>();
        presences.Setup(p => p.ObtenirParIdAsync(presence.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(presence);
        var historique = new Mock<IHistoriquePresenceRepository>();
        var horloge = new Mock<IDateTimeProvider>();
        var maintenant = DateTime.UtcNow;
        horloge.Setup(h => h.Maintenant).Returns(maintenant);
        var uow = new Mock<IUnitOfWork>();

        var handler = new JustifierPresenceHandler(presences.Object, historique.Object, horloge.Object, uow.Object);
        var commande = new JustifierPresenceCommand(etablissementId, presence.Id, StatutJustification.Justifiee);

        await handler.Handle(commande, CancellationToken.None);

        Assert.Equal(StatutJustification.Justifiee, presence.JustificationStatut);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
        historique.Verify(h => h.Ajouter(It.Is<HistoriquePresence>(x =>
            x.PresenceId == presence.Id && x.TypeAction == TypeActionHistoriquePresence.Justification)), Times.Once);
    }

    [Fact]
    public async Task Handle_refuse_si_presence_introuvable()
    {
        var etablissementId = Guid.NewGuid();
        var presences = new Mock<IPresenceRepository>();
        presences.Setup(p => p.ObtenirParIdAsync(It.IsAny<Guid>(), etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync((Presence?)null);
        var historique = new Mock<IHistoriquePresenceRepository>();
        var horloge = new Mock<IDateTimeProvider>();
        var uow = new Mock<IUnitOfWork>();

        var handler = new JustifierPresenceHandler(presences.Object, historique.Object, horloge.Object, uow.Object);
        var commande = new JustifierPresenceCommand(etablissementId, Guid.NewGuid(), StatutJustification.Justifiee);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(commande, CancellationToken.None));
    }
}
