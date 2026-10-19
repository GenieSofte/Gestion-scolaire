using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Stages.Commands.ReactiverStage;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Stages;

public class ReactiverStageHandlerTests
{
    private static Stage NouveauStageArchive(Guid etablissementId)
    {
        var stage = new Stage(
            etablissementId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            "Atelier Diallo & Fils", null, "Thème", Guid.NewGuid(),
            "Maître", null, null, new DateTime(2026, 3, 1), new DateTime(2026, 3, 29));
        stage.MarquerSupprime(Guid.NewGuid(), DateTime.UtcNow);
        return stage;
    }

    [Fact]
    public async Task Handle_reactive_le_stage_archive()
    {
        var etablissementId = Guid.NewGuid();
        var stageId = Guid.NewGuid();
        var stage = NouveauStageArchive(etablissementId);

        var stages = new Mock<IStageRepository>();
        stages.Setup(r => r.ObtenirParIdAsync(stageId, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(stage);

        var horloge = new Mock<IDateTimeProvider>();
        horloge.SetupGet(h => h.Maintenant).Returns(DateTime.UtcNow);

        var uow = new Mock<IUnitOfWork>();
        var handler = new ReactiverStageHandler(stages.Object, horloge.Object, uow.Object);

        await handler.Handle(new ReactiverStageCommand(etablissementId, stageId), CancellationToken.None);

        Assert.False(stage.EstSupprime);
        Assert.Null(stage.SupprimeParId);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_leve_une_exception_si_le_stage_est_introuvable()
    {
        var etablissementId = Guid.NewGuid();
        var stageId = Guid.NewGuid();

        var stages = new Mock<IStageRepository>();
        stages.Setup(r => r.ObtenirParIdAsync(stageId, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync((Stage?)null);

        var horloge = new Mock<IDateTimeProvider>();
        var uow = new Mock<IUnitOfWork>();
        var handler = new ReactiverStageHandler(stages.Object, horloge.Object, uow.Object);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() =>
            handler.Handle(new ReactiverStageCommand(etablissementId, stageId), CancellationToken.None));

        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
