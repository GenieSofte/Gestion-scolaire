using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.PeriodesFrais.Commands.ArchiverPeriodeFrais;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.PeriodesFrais;

public class ArchiverPeriodeFraisHandlerTests
{
    private static (Mock<IPeriodeFraisRepository> periodes, Mock<IDateTimeProvider> horloge, Mock<IUnitOfWork> uow, ArchiverPeriodeFraisHandler handler) CreerHandler()
    {
        var periodes = new Mock<IPeriodeFraisRepository>();
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(new DateTime(2026, 10, 6, 0, 0, 0, DateTimeKind.Utc));
        var uow = new Mock<IUnitOfWork>();
        var handler = new ArchiverPeriodeFraisHandler(periodes.Object, horloge.Object, uow.Object);
        return (periodes, horloge, uow, handler);
    }

    [Fact]
    public async Task Handle_archive_une_periode_de_frais_personnalisee_de_letablissement()
    {
        var (periodes, _, uow, handler) = CreerHandler();
        var etablissementId = Guid.NewGuid();
        var periode = new PeriodeFrais("TRIM1", "Trimestre 1", false, etablissementId);
        periodes.Setup(p => p.ObtenirParIdAsync(periode.Id, It.IsAny<CancellationToken>())).ReturnsAsync(periode);

        await handler.Handle(new ArchiverPeriodeFraisCommand(etablissementId, periode.Id, Guid.NewGuid()), CancellationToken.None);

        Assert.True(periode.EstSupprime);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_refuse_une_periode_systeme()
    {
        var (periodes, _, uow, handler) = CreerHandler();
        var periode = new PeriodeFrais("ANNUEL", "Annuel", true, null);
        periodes.Setup(p => p.ObtenirParIdAsync(periode.Id, It.IsAny<CancellationToken>())).ReturnsAsync(periode);

        await Assert.ThrowsAsync<ErreurValidationException>(
            () => handler.Handle(new ArchiverPeriodeFraisCommand(Guid.NewGuid(), periode.Id, Guid.NewGuid()), CancellationToken.None));

        Assert.False(periode.EstSupprime);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_refuse_une_periode_dun_autre_etablissement()
    {
        var (periodes, _, _, handler) = CreerHandler();
        var periode = new PeriodeFrais("TRIM1", "Trimestre 1", false, Guid.NewGuid());
        periodes.Setup(p => p.ObtenirParIdAsync(periode.Id, It.IsAny<CancellationToken>())).ReturnsAsync(periode);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(
            () => handler.Handle(new ArchiverPeriodeFraisCommand(Guid.NewGuid(), periode.Id, Guid.NewGuid()), CancellationToken.None));
    }
}
