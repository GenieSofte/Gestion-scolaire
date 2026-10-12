using GenieSoft.Application.Appareils.Queries.ObtenirStatutLicenceAppareil;
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Appareils;

public class ObtenirStatutLicenceAppareilHandlerTests
{
    [Fact]
    public async Task Handle_renvoie_le_statut_et_le_blocage_dun_appareil_refuse()
    {
        var appareilId = Guid.NewGuid();
        var etablissementId = Guid.NewGuid();
        var appareil = new Appareil(appareilId, etablissementId, "Tablette", "android");
        appareil.Refuser(DateTime.UtcNow);
        var repoMock = new Mock<IAppareilRepository>();
        repoMock.Setup(r => r.ObtenirParIdAsync(appareilId, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(appareil);
        var handler = new ObtenirStatutLicenceAppareilHandler(repoMock.Object);

        var resultat = await handler.Handle(new ObtenirStatutLicenceAppareilQuery(appareilId, etablissementId), CancellationToken.None);

        Assert.Equal(StatutLicenceAppareil.Refuse, resultat.Statut);
        Assert.True(resultat.EstBloque);
    }

    [Fact]
    public async Task Handle_renvoie_non_bloque_pour_un_appareil_autorise()
    {
        var appareilId = Guid.NewGuid();
        var etablissementId = Guid.NewGuid();
        var appareil = new Appareil(appareilId, etablissementId, "Tablette", "android");
        appareil.Valider(DateTime.UtcNow);
        var repoMock = new Mock<IAppareilRepository>();
        repoMock.Setup(r => r.ObtenirParIdAsync(appareilId, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(appareil);
        var handler = new ObtenirStatutLicenceAppareilHandler(repoMock.Object);

        var resultat = await handler.Handle(new ObtenirStatutLicenceAppareilQuery(appareilId, etablissementId), CancellationToken.None);

        Assert.Equal(StatutLicenceAppareil.Autorise, resultat.Statut);
        Assert.False(resultat.EstBloque);
    }

    [Fact]
    public async Task Handle_refuse_si_lappareil_est_introuvable()
    {
        var repoMock = new Mock<IAppareilRepository>();
        repoMock.Setup(r => r.ObtenirParIdAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync((Appareil?)null);
        var handler = new ObtenirStatutLicenceAppareilHandler(repoMock.Object);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() =>
            handler.Handle(new ObtenirStatutLicenceAppareilQuery(Guid.NewGuid(), Guid.NewGuid()), CancellationToken.None));
    }
}
