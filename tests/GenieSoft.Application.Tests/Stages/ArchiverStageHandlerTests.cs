using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Stages.Commands.ArchiverStage;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Stages;

public class ArchiverStageHandlerTests
{
    private static Stage NouveauStage(Guid etablissementId) => new(
        etablissementId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
        "Atelier Diallo & Fils", null, "Thème", Guid.NewGuid(),
        "Maître", null, null, new DateTime(2026, 3, 1), new DateTime(2026, 3, 29));

    [Fact]
    public async Task Handle_archive_le_stage()
    {
        var etablissementId = Guid.NewGuid();
        var stageId = Guid.NewGuid();
        var utilisateurId = Guid.NewGuid();
        var stage = NouveauStage(etablissementId);

        var stages = new Mock<IStageRepository>();
        stages.Setup(r => r.ObtenirParIdAsync(stageId, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(stage);

        var horloge = new Mock<IDateTimeProvider>();
        horloge.SetupGet(h => h.Maintenant).Returns(DateTime.UtcNow);

        var uow = new Mock<IUnitOfWork>();
        var handler = new ArchiverStageHandler(stages.Object, horloge.Object, uow.Object);

        await handler.Handle(new ArchiverStageCommand(etablissementId, stageId, utilisateurId), CancellationToken.None);

        Assert.True(stage.EstSupprime);
        Assert.Equal(utilisateurId, stage.SupprimeParId);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_le_stage_nappartient_pas_a_letablissement()
    {
        var etablissementId = Guid.NewGuid();
        var stageId = Guid.NewGuid();

        var stages = new Mock<IStageRepository>();
        stages.Setup(r => r.ObtenirParIdAsync(stageId, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync((Stage?)null);

        var horloge = new Mock<IDateTimeProvider>();
        var uow = new Mock<IUnitOfWork>();
        var handler = new ArchiverStageHandler(stages.Object, horloge.Object, uow.Object);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() =>
            handler.Handle(new ArchiverStageCommand(etablissementId, stageId, Guid.NewGuid()), CancellationToken.None));

        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
