using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Stages.Commands.ModifierStage;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Stages;

public class ModifierStageHandlerTests
{
    private static Stage NouveauStage(Guid etablissementId, Guid enseignantTuteurId) => new(
        etablissementId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
        "Atelier Diallo & Fils", "Niamey", "Maintenance de systèmes automatisés", enseignantTuteurId,
        "Issoufou Boubacar", "+227 90 00 00 00", "issoufou@atelier-diallo.ne",
        new DateTime(2026, 3, 1), new DateTime(2026, 3, 29));

    private static (ModifierStageHandler handler, Mock<IStageRepository> stages, Mock<IUnitOfWork> uow) CreerHandler(
        Guid etablissementId, Guid stageId, Guid enseignantTuteurId, bool stageTrouve = true, bool enseignantTrouve = true)
    {
        var stages = new Mock<IStageRepository>();
        stages.Setup(r => r.ObtenirParIdAsync(stageId, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(stageTrouve ? NouveauStage(etablissementId, enseignantTuteurId) : null);

        var enseignants = new Mock<IEnseignantRepository>();
        enseignants.Setup(r => r.ObtenirParIdAsync(enseignantTuteurId, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(enseignantTrouve ? new Enseignant(etablissementId, "Amadou", "Ibrahim", Guid.NewGuid()) : null);

        var horloge = new Mock<IDateTimeProvider>();
        horloge.SetupGet(h => h.Maintenant).Returns(DateTime.UtcNow);

        var uow = new Mock<IUnitOfWork>();
        var handler = new ModifierStageHandler(stages.Object, enseignants.Object, horloge.Object, uow.Object);

        return (handler, stages, uow);
    }

    [Fact]
    public async Task Handle_modifie_le_stage()
    {
        var etablissementId = Guid.NewGuid();
        var stageId = Guid.NewGuid();
        var enseignantTuteurId = Guid.NewGuid();
        var (handler, _, uow) = CreerHandler(etablissementId, stageId, enseignantTuteurId);

        await handler.Handle(new ModifierStageCommand(
            etablissementId, stageId, "Nouvelle Entreprise", "Adresse", "Nouveau thème", enseignantTuteurId,
            "Nouveau maître", null, null, new DateTime(2026, 4, 1), new DateTime(2026, 4, 30), 15m, "Bon stagiaire."),
            CancellationToken.None);

        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_le_stage_nappartient_pas_a_letablissement()
    {
        var etablissementId = Guid.NewGuid();
        var stageId = Guid.NewGuid();
        var enseignantTuteurId = Guid.NewGuid();
        var (handler, _, uow) = CreerHandler(etablissementId, stageId, enseignantTuteurId, stageTrouve: false);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(new ModifierStageCommand(
            etablissementId, stageId, "Entreprise", null, "Thème", enseignantTuteurId,
            "Maître", null, null, new DateTime(2026, 4, 1), new DateTime(2026, 4, 30), null, null),
            CancellationToken.None));

        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_le_tuteur_pedagogique_nappartient_pas_a_letablissement()
    {
        var etablissementId = Guid.NewGuid();
        var stageId = Guid.NewGuid();
        var enseignantTuteurId = Guid.NewGuid();
        var (handler, _, uow) = CreerHandler(etablissementId, stageId, enseignantTuteurId, enseignantTrouve: false);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(new ModifierStageCommand(
            etablissementId, stageId, "Entreprise", null, "Thème", enseignantTuteurId,
            "Maître", null, null, new DateTime(2026, 4, 1), new DateTime(2026, 4, 30), null, null),
            CancellationToken.None));

        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
