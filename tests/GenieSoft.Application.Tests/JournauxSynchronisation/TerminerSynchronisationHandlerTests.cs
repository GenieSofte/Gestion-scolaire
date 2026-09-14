using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.JournauxSynchronisation.Commands.TerminerSynchronisation;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.JournauxSynchronisation;

public class TerminerSynchronisationHandlerTests
{
    private readonly Guid _etablissementId = Guid.NewGuid();

    private (Mock<IJournalSynchronisationRepository> journaux, Mock<IAppareilRepository> appareils, Mock<IUnitOfWork> uow,
        TerminerSynchronisationHandler handler, JournalSynchronisation journal, Appareil appareil) CreerHandler()
    {
        var appareil = new Appareil(_etablissementId, "Tablette", "android");
        var journal = new JournalSynchronisation(_etablissementId, appareil.Id, DateTime.UtcNow);
        var journaux = new Mock<IJournalSynchronisationRepository>();
        var appareils = new Mock<IAppareilRepository>();
        var uow = new Mock<IUnitOfWork>();
        journaux.Setup(j => j.ObtenirParIdAsync(journal.Id, _etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(journal);
        appareils.Setup(a => a.ObtenirParIdAsync(appareil.Id, _etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(appareil);

        var handler = new TerminerSynchronisationHandler(journaux.Object, appareils.Object, uow.Object);
        return (journaux, appareils, uow, handler, journal, appareil);
    }

    [Fact]
    public async Task Handle_termine_le_journal_et_met_a_jour_lappareil()
    {
        var (_, _, uow, handler, journal, appareil) = CreerHandler();
        var commande = new TerminerSynchronisationCommand(_etablissementId, journal.Id, 10, 5);

        await handler.Handle(commande, CancellationToken.None);

        Assert.Equal(StatutSynchronisation.Terminee, journal.Statut);
        Assert.Equal(10, journal.EnregistrementsPousses);
        Assert.NotNull(appareil.DerniereSync);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_refuse_si_journal_introuvable()
    {
        var (journaux, appareils, uow, _, _, _) = CreerHandler();
        var handler = new TerminerSynchronisationHandler(journaux.Object, appareils.Object, uow.Object);
        var commande = new TerminerSynchronisationCommand(_etablissementId, Guid.NewGuid(), 1, 1);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(commande, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_refuse_si_journal_deja_termine()
    {
        var (_, _, _, handler, journal, _) = CreerHandler();
        journal.Terminer(1, 1, DateTime.UtcNow, DateTime.UtcNow);
        var commande = new TerminerSynchronisationCommand(_etablissementId, journal.Id, 2, 2);

        await Assert.ThrowsAsync<DomainException>(() => handler.Handle(commande, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_ignore_la_mise_a_jour_de_lappareil_si_introuvable()
    {
        var (journaux, appareils, uow, _, journal, appareil) = CreerHandler();
        appareils.Setup(a => a.ObtenirParIdAsync(appareil.Id, _etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Appareil?)null);
        var handler = new TerminerSynchronisationHandler(journaux.Object, appareils.Object, uow.Object);
        var commande = new TerminerSynchronisationCommand(_etablissementId, journal.Id, 10, 5);

        await handler.Handle(commande, CancellationToken.None);

        Assert.Equal(StatutSynchronisation.Terminee, journal.Statut);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
