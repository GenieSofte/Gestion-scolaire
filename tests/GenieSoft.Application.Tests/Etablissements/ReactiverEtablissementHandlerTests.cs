using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Etablissements.Commands.ReactiverEtablissement;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Etablissements;

public class ReactiverEtablissementHandlerTests
{
    [Fact]
    public async Task Handle_reactive_letablissement()
    {
        var etablissement = new Etablissement(Guid.NewGuid(), "École Test", Secteur.Prive);
        etablissement.Suspendre("Impayé", DateTime.UtcNow);
        var repoMock = new Mock<IEtablissementRepository>();
        repoMock.Setup(r => r.ObtenirParIdAsync(etablissement.Id, It.IsAny<CancellationToken>())).ReturnsAsync(etablissement);
        var uowMock = new Mock<IUnitOfWork>();
        var handler = new ReactiverEtablissementHandler(repoMock.Object, uowMock.Object);

        await handler.Handle(new ReactiverEtablissementCommand(etablissement.Id), CancellationToken.None);

        Assert.False(etablissement.EstSuspendu);
        Assert.Null(etablissement.MotifSuspension);
        uowMock.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_letablissement_est_introuvable()
    {
        var repoMock = new Mock<IEtablissementRepository>();
        repoMock.Setup(r => r.ObtenirParIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync((Etablissement?)null);
        var uowMock = new Mock<IUnitOfWork>();
        var handler = new ReactiverEtablissementHandler(repoMock.Object, uowMock.Object);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() =>
            handler.Handle(new ReactiverEtablissementCommand(Guid.NewGuid()), CancellationToken.None));
    }
}
