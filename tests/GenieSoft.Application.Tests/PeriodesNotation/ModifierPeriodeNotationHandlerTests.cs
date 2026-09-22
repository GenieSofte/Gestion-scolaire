using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.PeriodesNotation.Commands.ModifierPeriodeNotation;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.PeriodesNotation;

public class ModifierPeriodeNotationHandlerTests
{
    [Fact]
    public async Task Handle_modifie_la_periode_de_notation_existante()
    {
        var etablissementId = Guid.NewGuid();
        var periode = new PeriodeNotation(etablissementId, Guid.NewGuid(), "1er trimestre",
            new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(2026, 12, 20, 0, 0, 0, DateTimeKind.Utc));
        var repo = new Mock<IPeriodeNotationRepository>();
        repo.Setup(r => r.ObtenirParIdAsync(periode.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(periode);
        var horloge = new Mock<IDateTimeProvider>();
        horloge.SetupGet(h => h.Maintenant).Returns(DateTime.UtcNow);
        var uow = new Mock<IUnitOfWork>();
        var handler = new ModifierPeriodeNotationHandler(repo.Object, horloge.Object, uow.Object);

        var nouveauDebut = new DateTime(2026, 9, 5, 0, 0, 0, DateTimeKind.Utc);
        var nouveauFin = new DateTime(2026, 12, 22, 0, 0, 0, DateTimeKind.Utc);
        await handler.Handle(new ModifierPeriodeNotationCommand(etablissementId, periode.Id, "Trimestre 1", nouveauDebut, nouveauFin), CancellationToken.None);

        Assert.Equal("Trimestre 1", periode.Nom);
        Assert.Equal(nouveauDebut, periode.DateDebut);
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
        var handler = new ModifierPeriodeNotationHandler(repo.Object, horloge.Object, uow.Object);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() =>
            handler.Handle(new ModifierPeriodeNotationCommand(etablissementId, Guid.NewGuid(), "1er trimestre",
                new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(2026, 12, 20, 0, 0, 0, DateTimeKind.Utc)), CancellationToken.None));
    }
}
