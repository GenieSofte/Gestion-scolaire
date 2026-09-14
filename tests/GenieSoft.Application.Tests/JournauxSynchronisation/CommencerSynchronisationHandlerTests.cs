using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.JournauxSynchronisation.Commands.CommencerSynchronisation;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.JournauxSynchronisation;

public class CommencerSynchronisationHandlerTests
{
    [Fact]
    public async Task Handle_cree_un_journal_en_cours_pour_lappareil()
    {
        var etablissementId = Guid.NewGuid();
        var appareil = new Appareil(etablissementId, "Tablette", "android");
        var appareils = new Mock<IAppareilRepository>();
        var journaux = new Mock<IJournalSynchronisationRepository>();
        var uow = new Mock<IUnitOfWork>();
        appareils.Setup(a => a.ObtenirParIdAsync(appareil.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(appareil);

        var handler = new CommencerSynchronisationHandler(appareils.Object, journaux.Object, uow.Object);
        var commande = new CommencerSynchronisationCommand(etablissementId, appareil.Id);

        var id = await handler.Handle(commande, CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
        journaux.Verify(j => j.Ajouter(It.Is<JournalSynchronisation>(x => x.AppareilId == appareil.Id && x.Id == id)), Times.Once);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_refuse_si_appareil_introuvable()
    {
        var etablissementId = Guid.NewGuid();
        var appareils = new Mock<IAppareilRepository>();
        var journaux = new Mock<IJournalSynchronisationRepository>();
        var uow = new Mock<IUnitOfWork>();
        var handler = new CommencerSynchronisationHandler(appareils.Object, journaux.Object, uow.Object);
        var commande = new CommencerSynchronisationCommand(etablissementId, Guid.NewGuid());

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(commande, CancellationToken.None));
    }
}
