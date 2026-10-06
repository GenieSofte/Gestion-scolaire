using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Presences.Queries.ObtenirHistoriquePresence;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Moq;

namespace GenieSoft.Application.Tests.Presences;

public class ObtenirHistoriquePresenceHandlerTests
{
    [Fact]
    public async Task Handle_retourne_lhistorique_dune_presence_existante()
    {
        var etablissementId = Guid.NewGuid();
        var presence = new Presence(etablissementId, Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow, StatutPresence.Absent);
        var ligneHistorique = new HistoriquePresence(
            etablissementId, presence.Id, TypeActionHistoriquePresence.Creation,
            null, StatutPresence.Absent, null, null, null, null, Guid.NewGuid(), DateTime.UtcNow);

        var presences = new Mock<IPresenceRepository>();
        presences.Setup(p => p.ObtenirParIdAsync(presence.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(presence);
        var historique = new Mock<IHistoriquePresenceRepository>();
        historique.Setup(h => h.ObtenirParPresenceAsync(presence.Id, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([ligneHistorique]);

        var handler = new ObtenirHistoriquePresenceHandler(presences.Object, historique.Object);
        var resultat = await handler.Handle(new ObtenirHistoriquePresenceQuery(etablissementId, presence.Id), CancellationToken.None);

        var ligne = Assert.Single(resultat);
        Assert.Equal(ligneHistorique.Id, ligne.Id);
        Assert.Equal(TypeActionHistoriquePresence.Creation, ligne.TypeAction);
    }

    [Fact]
    public async Task Handle_refuse_si_presence_introuvable()
    {
        var etablissementId = Guid.NewGuid();
        var presences = new Mock<IPresenceRepository>();
        presences.Setup(p => p.ObtenirParIdAsync(It.IsAny<Guid>(), etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync((Presence?)null);
        var historique = new Mock<IHistoriquePresenceRepository>();

        var handler = new ObtenirHistoriquePresenceHandler(presences.Object, historique.Object);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(
            () => handler.Handle(new ObtenirHistoriquePresenceQuery(etablissementId, Guid.NewGuid()), CancellationToken.None));
    }
}
