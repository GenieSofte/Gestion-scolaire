using GenieSoft.Application.Appareils.Commands.ChangerStatutLicenceAppareil;
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Appareils;

public class ChangerStatutLicenceAppareilHandlerTests
{
    [Fact]
    public async Task Handle_autorise_lappareil()
    {
        var appareilId = Guid.NewGuid();
        var etablissementId = Guid.NewGuid();
        var appareil = new Appareil(appareilId, etablissementId, "Tablette", "android");
        var repoMock = new Mock<IAppareilRepository>();
        repoMock.Setup(r => r.ObtenirParIdAsync(appareilId, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(appareil);
        var uowMock = new Mock<IUnitOfWork>();
        var handler = new ChangerStatutLicenceAppareilHandler(repoMock.Object, uowMock.Object);

        await handler.Handle(new ChangerStatutLicenceAppareilCommand(appareilId, etablissementId, Autoriser: true), CancellationToken.None);

        Assert.Equal(StatutLicenceAppareil.Autorise, appareil.StatutLicence);
        uowMock.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_refuse_lappareil()
    {
        var appareilId = Guid.NewGuid();
        var etablissementId = Guid.NewGuid();
        var appareil = new Appareil(appareilId, etablissementId, "Tablette", "android");
        var repoMock = new Mock<IAppareilRepository>();
        repoMock.Setup(r => r.ObtenirParIdAsync(appareilId, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(appareil);
        var uowMock = new Mock<IUnitOfWork>();
        var handler = new ChangerStatutLicenceAppareilHandler(repoMock.Object, uowMock.Object);

        await handler.Handle(new ChangerStatutLicenceAppareilCommand(appareilId, etablissementId, Autoriser: false), CancellationToken.None);

        Assert.Equal(StatutLicenceAppareil.Refuse, appareil.StatutLicence);
    }

    [Fact]
    public async Task Handle_refuse_si_lappareil_est_introuvable()
    {
        var repoMock = new Mock<IAppareilRepository>();
        repoMock.Setup(r => r.ObtenirParIdAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync((Appareil?)null);
        var uowMock = new Mock<IUnitOfWork>();
        var handler = new ChangerStatutLicenceAppareilHandler(repoMock.Object, uowMock.Object);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() =>
            handler.Handle(new ChangerStatutLicenceAppareilCommand(Guid.NewGuid(), Guid.NewGuid(), Autoriser: true), CancellationToken.None));
    }

    /// <summary>CiblerSecondaire route la décision de l'opérateur vers l'emplacement
    /// secondaire (ValiderSecondaire) au lieu du poste principal — consommé par Task 15/18
    /// pour statuer sur une seconde machine détectée sous le même AppareilId (corrige C4).</summary>
    [Fact]
    public async Task Handle_cible_secondaire_autorise_promeut_lempreinte_secondaire_en_principale()
    {
        var appareilId = Guid.NewGuid();
        var etablissementId = Guid.NewGuid();
        var appareil = new Appareil(appareilId, etablissementId, "Tablette", "android");
        appareil.EnregistrerContact("empreinte-principale", DateTime.UtcNow);
        appareil.Valider(DateTime.UtcNow);
        appareil.EnregistrerContact("empreinte-secondaire", DateTime.UtcNow);
        var repoMock = new Mock<IAppareilRepository>();
        repoMock.Setup(r => r.ObtenirParIdAsync(appareilId, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(appareil);
        var uowMock = new Mock<IUnitOfWork>();
        var handler = new ChangerStatutLicenceAppareilHandler(repoMock.Object, uowMock.Object);

        await handler.Handle(new ChangerStatutLicenceAppareilCommand(appareilId, etablissementId, Autoriser: true, CiblerSecondaire: true), CancellationToken.None);

        Assert.Equal("empreinte-secondaire", appareil.EmpreinteMaterielle);
        Assert.Equal(StatutLicenceAppareil.Autorise, appareil.StatutLicence);
        Assert.Null(appareil.EmpreinteSecondaire);
        uowMock.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_cible_secondaire_refuse_laisse_le_poste_principal_intact()
    {
        var appareilId = Guid.NewGuid();
        var etablissementId = Guid.NewGuid();
        var appareil = new Appareil(appareilId, etablissementId, "Tablette", "android");
        appareil.EnregistrerContact("empreinte-principale", DateTime.UtcNow);
        appareil.Valider(DateTime.UtcNow);
        appareil.EnregistrerContact("empreinte-secondaire", DateTime.UtcNow);
        var repoMock = new Mock<IAppareilRepository>();
        repoMock.Setup(r => r.ObtenirParIdAsync(appareilId, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(appareil);
        var uowMock = new Mock<IUnitOfWork>();
        var handler = new ChangerStatutLicenceAppareilHandler(repoMock.Object, uowMock.Object);

        await handler.Handle(new ChangerStatutLicenceAppareilCommand(appareilId, etablissementId, Autoriser: false, CiblerSecondaire: true), CancellationToken.None);

        Assert.Equal("empreinte-principale", appareil.EmpreinteMaterielle);
        Assert.Equal(StatutLicenceAppareil.Autorise, appareil.StatutLicence);
        Assert.Equal(StatutLicenceAppareil.Refuse, appareil.StatutSecondaire);
    }
}
