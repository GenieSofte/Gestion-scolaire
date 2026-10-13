using GenieSoft.Application.Appareils.Commands.EnregistrerContactLicenceAppareil;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Appareils;

public class EnregistrerContactLicenceAppareilHandlerTests
{
    [Fact]
    public async Task Handle_cree_lappareil_sil_nexiste_pas_et_renvoie_son_statut()
    {
        var appareilId = Guid.NewGuid();
        var etablissementId = Guid.NewGuid();
        var repoMock = new Mock<IAppareilRepository>();
        repoMock.Setup(r => r.ObtenirParIdAsync(appareilId, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync((Appareil?)null);
        var uowMock = new Mock<IUnitOfWork>();
        var handler = new EnregistrerContactLicenceAppareilHandler(repoMock.Object, uowMock.Object);

        var resultat = await handler.Handle(
            new EnregistrerContactLicenceAppareilCommand(appareilId, etablissementId, "Poste accueil", "Desktop", "empreinte-abc"),
            CancellationToken.None);

        Assert.Equal(StatutLicenceAppareil.EnAttente, resultat.Statut);
        Assert.False(resultat.EstBloque);
        repoMock.Verify(r => r.Ajouter(It.Is<Appareil>(a => a.Id == appareilId && a.EmpreinteMaterielle == "empreinte-abc")), Times.Once);
        uowMock.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_appareil_existant_et_deja_autorise_renvoie_non_bloque()
    {
        var appareilId = Guid.NewGuid();
        var etablissementId = Guid.NewGuid();
        var existant = new Appareil(appareilId, etablissementId, "Poste accueil", "Desktop");
        existant.EnregistrerContact("empreinte-abc", DateTime.UtcNow);
        existant.Valider(DateTime.UtcNow);
        var repoMock = new Mock<IAppareilRepository>();
        repoMock.Setup(r => r.ObtenirParIdAsync(appareilId, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(existant);
        var uowMock = new Mock<IUnitOfWork>();
        var handler = new EnregistrerContactLicenceAppareilHandler(repoMock.Object, uowMock.Object);

        var resultat = await handler.Handle(
            new EnregistrerContactLicenceAppareilCommand(appareilId, etablissementId, "Poste accueil", "Desktop", "empreinte-abc"),
            CancellationToken.None);

        Assert.Equal(StatutLicenceAppareil.Autorise, resultat.Statut);
        Assert.False(resultat.EstBloque);
        repoMock.Verify(r => r.Ajouter(It.IsAny<Appareil>()), Times.Never);
    }

    /// <summary>Une empreinte différente de la principale n'écrase plus celle-ci (défaut C4) :
    /// elle ouvre son propre emplacement secondaire, en attente avec son propre délai de
    /// grâce (pas encore bloquée tout de suite) — reproduit ici du point de vue de l'appel
    /// courant (EvaluerLicencePour), pas du point de vue du poste principal.</summary>
    [Fact]
    public async Task Handle_nouvelle_empreinte_differente_de_la_principale_ouvre_lemplacement_secondaire_en_attente()
    {
        var appareilId = Guid.NewGuid();
        var etablissementId = Guid.NewGuid();
        var existant = new Appareil(appareilId, etablissementId, "Poste accueil", "Desktop");
        existant.EnregistrerContact("empreinte-abc", DateTime.UtcNow);
        existant.Valider(DateTime.UtcNow);
        var repoMock = new Mock<IAppareilRepository>();
        repoMock.Setup(r => r.ObtenirParIdAsync(appareilId, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(existant);
        var uowMock = new Mock<IUnitOfWork>();
        var handler = new EnregistrerContactLicenceAppareilHandler(repoMock.Object, uowMock.Object);

        var resultat = await handler.Handle(
            new EnregistrerContactLicenceAppareilCommand(appareilId, etablissementId, "Poste accueil", "Desktop", "empreinte-xyz"),
            CancellationToken.None);

        Assert.Equal(StatutLicenceAppareil.EnAttente, resultat.Statut);
        Assert.False(resultat.EstBloque);
        Assert.Equal("empreinte-xyz", existant.EmpreinteSecondaire);
    }
}
