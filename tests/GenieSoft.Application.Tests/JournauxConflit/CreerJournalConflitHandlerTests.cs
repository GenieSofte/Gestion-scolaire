using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.JournauxConflit.Commands.CreerJournalConflit;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.JournauxConflit;

public class CreerJournalConflitHandlerTests
{
    [Fact]
    public async Task Handle_cree_un_conflit_sans_appareils_sources()
    {
        var etablissementId = Guid.NewGuid();
        var conflits = new Mock<IJournalConflitRepository>();
        var appareils = new Mock<IAppareilRepository>();
        var uow = new Mock<IUnitOfWork>();
        var handler = new CreerJournalConflitHandler(conflits.Object, appareils.Object, uow.Object);
        var commande = new CreerJournalConflitCommand(etablissementId, "eleve", Guid.NewGuid(), null, null, null);

        var id = await handler.Handle(commande, CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
        conflits.Verify(c => c.Ajouter(It.Is<JournalConflit>(x => x.NomTable == "eleve" && x.Id == id)), Times.Once);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_cree_un_conflit_avec_deux_appareils_sources_valides()
    {
        var etablissementId = Guid.NewGuid();
        var appareil1 = new Appareil(etablissementId, "Tablette 1", "android");
        var appareil2 = new Appareil(etablissementId, "Tablette 2", "android");
        var conflits = new Mock<IJournalConflitRepository>();
        var appareils = new Mock<IAppareilRepository>();
        var uow = new Mock<IUnitOfWork>();
        appareils.Setup(a => a.ObtenirParIdAsync(appareil1.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(appareil1);
        appareils.Setup(a => a.ObtenirParIdAsync(appareil2.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(appareil2);
        var handler = new CreerJournalConflitHandler(conflits.Object, appareils.Object, uow.Object);
        var commande = new CreerJournalConflitCommand(etablissementId, "eleve", Guid.NewGuid(), appareil1.Id, appareil2.Id, "{}");

        var id = await handler.Handle(commande, CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
    }

    [Fact]
    public async Task Handle_refuse_si_appareil_source_1_introuvable()
    {
        var etablissementId = Guid.NewGuid();
        var conflits = new Mock<IJournalConflitRepository>();
        var appareils = new Mock<IAppareilRepository>();
        var uow = new Mock<IUnitOfWork>();
        var handler = new CreerJournalConflitHandler(conflits.Object, appareils.Object, uow.Object);
        var commande = new CreerJournalConflitCommand(etablissementId, "eleve", Guid.NewGuid(), Guid.NewGuid(), null, null);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(commande, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_refuse_si_appareil_source_2_introuvable()
    {
        var etablissementId = Guid.NewGuid();
        var appareil1 = new Appareil(etablissementId, "Tablette 1", "android");
        var conflits = new Mock<IJournalConflitRepository>();
        var appareils = new Mock<IAppareilRepository>();
        var uow = new Mock<IUnitOfWork>();
        appareils.Setup(a => a.ObtenirParIdAsync(appareil1.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(appareil1);
        var handler = new CreerJournalConflitHandler(conflits.Object, appareils.Object, uow.Object);
        var commande = new CreerJournalConflitCommand(etablissementId, "eleve", Guid.NewGuid(), appareil1.Id, Guid.NewGuid(), null);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(commande, CancellationToken.None));

        conflits.Verify(c => c.Ajouter(It.IsAny<JournalConflit>()), Times.Never);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
