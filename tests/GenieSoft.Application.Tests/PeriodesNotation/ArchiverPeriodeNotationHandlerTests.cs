using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.PeriodesNotation.Commands.ArchiverPeriodeNotation;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.PeriodesNotation;

public class ArchiverPeriodeNotationHandlerTests
{
    [Fact]
    public async Task Handle_archive_la_periode_de_notation_existante()
    {
        var etablissementId = Guid.NewGuid();
        var utilisateurId = Guid.NewGuid();
        var periode = new PeriodeNotation(etablissementId, Guid.NewGuid(), "1er trimestre",
            new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(2026, 12, 20, 0, 0, 0, DateTimeKind.Utc));
        var repo = new Mock<IPeriodeNotationRepository>();
        repo.Setup(r => r.ObtenirParIdAsync(periode.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(periode);
        var horloge = new Mock<IDateTimeProvider>();
        horloge.SetupGet(h => h.Maintenant).Returns(DateTime.UtcNow);
        var uow = new Mock<IUnitOfWork>();
        var handler = new ArchiverPeriodeNotationHandler(repo.Object, horloge.Object, uow.Object);

        await handler.Handle(new ArchiverPeriodeNotationCommand(etablissementId, periode.Id, utilisateurId), CancellationToken.None);

        Assert.True(periode.EstSupprime);
        Assert.Equal(utilisateurId, periode.SupprimeParId);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_leve_une_exception_si_la_periode_est_introuvable()
    {
        var etablissementId = Guid.NewGuid();
        var repo = new Mock<IPeriodeNotationRepository>();
        repo.Setup(r => r.ObtenirParIdAsync(It.IsAny<Guid>(), etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync((PeriodeNotation?)null);
        var horloge = new Mock<IDateTimeProvider>();
        var uow = new Mock<IUnitOfWork>();
        var handler = new ArchiverPeriodeNotationHandler(repo.Object, horloge.Object, uow.Object);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() =>
            handler.Handle(new ArchiverPeriodeNotationCommand(etablissementId, Guid.NewGuid(), null), CancellationToken.None));
    }
}
