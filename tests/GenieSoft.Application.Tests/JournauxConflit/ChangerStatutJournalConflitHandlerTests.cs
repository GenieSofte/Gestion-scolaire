using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.JournauxConflit.Commands.ChangerStatutJournalConflit;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.JournauxConflit;

public class ChangerStatutJournalConflitHandlerTests
{
    [Fact]
    public async Task Handle_change_le_statut_vers_Resolu_et_renseigne_resolu_par()
    {
        var etablissementId = Guid.NewGuid();
        var conflit = new JournalConflit(etablissementId, "eleve", Guid.NewGuid(), null, null, null, DateTime.UtcNow);
        var conflits = new Mock<IJournalConflitRepository>();
        var uow = new Mock<IUnitOfWork>();
        conflits.Setup(c => c.ObtenirParIdAsync(conflit.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(conflit);
        var resoluPar = Guid.NewGuid();

        var handler = new ChangerStatutJournalConflitHandler(conflits.Object, uow.Object);
        var commande = new ChangerStatutJournalConflitCommand(etablissementId, conflit.Id, StatutConflit.Resolu, resoluPar);

        await handler.Handle(commande, CancellationToken.None);

        Assert.Equal(StatutConflit.Resolu, conflit.Statut);
        Assert.Equal(resoluPar, conflit.ResoluParId);
        Assert.NotNull(conflit.ResoluLe);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_refuse_si_conflit_introuvable()
    {
        var conflits = new Mock<IJournalConflitRepository>();
        var uow = new Mock<IUnitOfWork>();
        var handler = new ChangerStatutJournalConflitHandler(conflits.Object, uow.Object);
        var commande = new ChangerStatutJournalConflitCommand(Guid.NewGuid(), Guid.NewGuid(), StatutConflit.EnAnalyse, null);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(commande, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_change_le_statut_vers_EnAnalyse_sans_renseigner_resolu()
    {
        var etablissementId = Guid.NewGuid();
        var conflit = new JournalConflit(etablissementId, "eleve", Guid.NewGuid(), null, null, null, DateTime.UtcNow);
        var conflits = new Mock<IJournalConflitRepository>();
        var uow = new Mock<IUnitOfWork>();
        conflits.Setup(c => c.ObtenirParIdAsync(conflit.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(conflit);

        var handler = new ChangerStatutJournalConflitHandler(conflits.Object, uow.Object);
        var commande = new ChangerStatutJournalConflitCommand(etablissementId, conflit.Id, StatutConflit.EnAnalyse, null);

        await handler.Handle(commande, CancellationToken.None);

        Assert.Equal(StatutConflit.EnAnalyse, conflit.Statut);
        Assert.Null(conflit.ResoluLe);
        Assert.Null(conflit.ResoluParId);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_change_le_statut_vers_Ignore_et_renseigne_resolu_le()
    {
        var etablissementId = Guid.NewGuid();
        var conflit = new JournalConflit(etablissementId, "eleve", Guid.NewGuid(), null, null, null, DateTime.UtcNow);
        var conflits = new Mock<IJournalConflitRepository>();
        var uow = new Mock<IUnitOfWork>();
        conflits.Setup(c => c.ObtenirParIdAsync(conflit.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(conflit);

        var handler = new ChangerStatutJournalConflitHandler(conflits.Object, uow.Object);
        var commande = new ChangerStatutJournalConflitCommand(etablissementId, conflit.Id, StatutConflit.Ignore, null);

        await handler.Handle(commande, CancellationToken.None);

        Assert.Equal(StatutConflit.Ignore, conflit.Statut);
        Assert.NotNull(conflit.ResoluLe);
        Assert.Null(conflit.ResoluParId);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
