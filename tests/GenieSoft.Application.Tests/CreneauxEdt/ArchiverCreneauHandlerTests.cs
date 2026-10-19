using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.CreneauxEdt.Commands.ArchiverCreneau;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.CreneauxEdt;

public class ArchiverCreneauHandlerTests
{
    [Fact]
    public async Task Handle_archive_le_creneau_existant()
    {
        var etablissementId = Guid.NewGuid();
        var utilisateurId = Guid.NewGuid();
        var creneau = new CreneauEdt(etablissementId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            1, TimeSpan.FromHours(8), TimeSpan.FromHours(9));
        var repo = new Mock<ICreneauEdtRepository>();
        repo.Setup(r => r.ObtenirParIdAsync(creneau.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(creneau);
        var maintenant = DateTime.UtcNow;
        var horloge = new Mock<IDateTimeProvider>();
        horloge.SetupGet(h => h.Maintenant).Returns(maintenant);
        var uow = new Mock<IUnitOfWork>();
        var journalAudit = new Mock<IJournalAuditRepository>();
        var handler = new ArchiverCreneauHandler(repo.Object, horloge.Object, journalAudit.Object, uow.Object);

        await handler.Handle(new ArchiverCreneauCommand(etablissementId, creneau.Id, utilisateurId), CancellationToken.None);

        Assert.True(creneau.EstSupprime);
        Assert.Equal(utilisateurId, creneau.SupprimeParId);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
        journalAudit.Verify(j => j.Ajouter(It.Is<GenieSoft.Domain.Entities.JournalAudit>(a =>
            a.UtilisateurId == utilisateurId
            && a.Module == GenieSoft.Domain.Common.ModulesAudit.EmploiDuTemps
            && a.Action == GenieSoft.Domain.Common.ActionsAudit.Archivage
            && a.TypeEntite == nameof(CreneauEdt)
            && a.EntiteId == creneau.Id)), Times.Once);
    }

    [Fact]
    public async Task Handle_necrit_aucune_entree_de_journal_audit_sans_utilisateur()
    {
        var etablissementId = Guid.NewGuid();
        var creneau = new CreneauEdt(etablissementId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            1, TimeSpan.FromHours(8), TimeSpan.FromHours(9));
        var repo = new Mock<ICreneauEdtRepository>();
        repo.Setup(r => r.ObtenirParIdAsync(creneau.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(creneau);
        var horloge = new Mock<IDateTimeProvider>();
        var uow = new Mock<IUnitOfWork>();
        var journalAudit = new Mock<IJournalAuditRepository>();
        var handler = new ArchiverCreneauHandler(repo.Object, horloge.Object, journalAudit.Object, uow.Object);

        await handler.Handle(new ArchiverCreneauCommand(etablissementId, creneau.Id, null), CancellationToken.None);

        journalAudit.Verify(j => j.Ajouter(It.IsAny<GenieSoft.Domain.Entities.JournalAudit>()), Times.Never);
    }

    [Fact]
    public async Task Handle_leve_une_exception_si_le_creneau_est_introuvable()
    {
        var etablissementId = Guid.NewGuid();
        var repo = new Mock<ICreneauEdtRepository>();
        repo.Setup(r => r.ObtenirParIdAsync(It.IsAny<Guid>(), etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync((CreneauEdt?)null);
        var horloge = new Mock<IDateTimeProvider>();
        var uow = new Mock<IUnitOfWork>();
        var journalAudit = new Mock<IJournalAuditRepository>();
        var handler = new ArchiverCreneauHandler(repo.Object, horloge.Object, journalAudit.Object, uow.Object);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() =>
            handler.Handle(new ArchiverCreneauCommand(etablissementId, Guid.NewGuid(), null), CancellationToken.None));
    }
}
