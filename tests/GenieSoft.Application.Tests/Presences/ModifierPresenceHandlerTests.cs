using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Presences.Commands.ModifierPresence;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Moq;

namespace GenieSoft.Application.Tests.Presences;

public class ModifierPresenceHandlerTests
{
    [Fact]
    public async Task Handle_modifie_le_statut_et_le_motif_dune_presence_existante()
    {
        var etablissementId = Guid.NewGuid();
        var presence = new Presence(etablissementId, Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow, StatutPresence.Present);
        var motif = new MotifAbsence("MALADIE", "Maladie", systeme: true, etablissementId: null);

        var presences = new Mock<IPresenceRepository>();
        presences.Setup(p => p.ObtenirParIdAsync(presence.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(presence);
        var motifs = new Mock<IMotifAbsenceRepository>();
        motifs.Setup(m => m.ObtenirParIdAsync(motif.Id, It.IsAny<CancellationToken>())).ReturnsAsync(motif);
        var historique = new Mock<IHistoriquePresenceRepository>();
        var horloge = new Mock<IDateTimeProvider>();
        var maintenant = DateTime.UtcNow;
        horloge.Setup(h => h.Maintenant).Returns(maintenant);
        var uow = new Mock<IUnitOfWork>();

        var handler = new ModifierPresenceHandler(presences.Object, motifs.Object, historique.Object, horloge.Object, uow.Object);
        var commande = new ModifierPresenceCommand(etablissementId, presence.Id, StatutPresence.Absent, motif.Id);

        await handler.Handle(commande, CancellationToken.None);

        Assert.Equal(StatutPresence.Absent, presence.Statut);
        Assert.Equal(motif.Id, presence.MotifAbsenceId);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
        historique.Verify(h => h.Ajouter(It.Is<HistoriquePresence>(x =>
            x.PresenceId == presence.Id && x.TypeAction == TypeActionHistoriquePresence.Modification)), Times.Once);
    }

    [Fact]
    public async Task Handle_refuse_si_presence_introuvable()
    {
        var etablissementId = Guid.NewGuid();
        var presences = new Mock<IPresenceRepository>();
        presences.Setup(p => p.ObtenirParIdAsync(It.IsAny<Guid>(), etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync((Presence?)null);
        var motifs = new Mock<IMotifAbsenceRepository>();
        var historique = new Mock<IHistoriquePresenceRepository>();
        var horloge = new Mock<IDateTimeProvider>();
        var uow = new Mock<IUnitOfWork>();

        var handler = new ModifierPresenceHandler(presences.Object, motifs.Object, historique.Object, horloge.Object, uow.Object);
        var commande = new ModifierPresenceCommand(etablissementId, Guid.NewGuid(), StatutPresence.Absent, null);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(commande, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_refuse_si_motif_absence_introuvable()
    {
        var etablissementId = Guid.NewGuid();
        var presence = new Presence(etablissementId, Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow, StatutPresence.Present);
        var presences = new Mock<IPresenceRepository>();
        presences.Setup(p => p.ObtenirParIdAsync(presence.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(presence);
        var motifs = new Mock<IMotifAbsenceRepository>();
        motifs.Setup(m => m.ObtenirParIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync((MotifAbsence?)null);
        var historique = new Mock<IHistoriquePresenceRepository>();
        var horloge = new Mock<IDateTimeProvider>();
        var uow = new Mock<IUnitOfWork>();

        var handler = new ModifierPresenceHandler(presences.Object, motifs.Object, historique.Object, horloge.Object, uow.Object);
        var commande = new ModifierPresenceCommand(etablissementId, presence.Id, StatutPresence.Absent, Guid.NewGuid());

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(commande, CancellationToken.None));
    }
}
