using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Evaluations.Commands.ModifierEvaluation;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Evaluations;

public class ModifierEvaluationHandlerTests
{
    private static readonly DateTime Maintenant = new(2026, 9, 5, 10, 0, 0, DateTimeKind.Utc);

    private static Evaluation CreerEvaluationBrouillon(Guid etablissementId) => new(
        etablissementId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
        "Devoir n°1", new DateTime(2026, 9, 10, 0, 0, 0, DateTimeKind.Utc), 20, 1);

    [Fact]
    public async Task Handle_modifie_une_evaluation_en_brouillon()
    {
        var etablissementId = Guid.NewGuid();
        var evaluation = CreerEvaluationBrouillon(etablissementId);
        var evaluations = new Mock<IEvaluationRepository>();
        evaluations.Setup(r => r.ObtenirParIdAsync(evaluation.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(evaluation);
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(Maintenant);
        var uow = new Mock<IUnitOfWork>();
        var handler = new ModifierEvaluationHandler(evaluations.Object, horloge.Object, uow.Object);
        var nouvelleDate = new DateTime(2026, 9, 15, 0, 0, 0, DateTimeKind.Utc);

        await handler.Handle(
            new ModifierEvaluationCommand(etablissementId, evaluation.Id, "Devoir n°1 bis", nouvelleDate, 10, 2),
            CancellationToken.None);

        Assert.Equal("Devoir n°1 bis", evaluation.Nom);
        Assert.Equal(nouvelleDate, evaluation.DateEvaluation);
        Assert.Equal(10, evaluation.NoteMaximale);
        Assert.Equal(2, evaluation.Coefficient);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_levaluation_est_introuvable()
    {
        var etablissementId = Guid.NewGuid();
        var evaluationId = Guid.NewGuid();
        var evaluations = new Mock<IEvaluationRepository>();
        evaluations.Setup(r => r.ObtenirParIdAsync(evaluationId, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync((Evaluation?)null);
        var horloge = new Mock<IDateTimeProvider>();
        var uow = new Mock<IUnitOfWork>();
        var handler = new ModifierEvaluationHandler(evaluations.Object, horloge.Object, uow.Object);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(
            new ModifierEvaluationCommand(etablissementId, evaluationId, "Devoir", DateTime.UtcNow, null, null), CancellationToken.None));
    }

    [Fact]
    public async Task Handle_propage_le_DomainException_si_levaluation_nest_plus_en_brouillon()
    {
        var etablissementId = Guid.NewGuid();
        var evaluation = CreerEvaluationBrouillon(etablissementId);
        evaluation.Soumettre(Guid.NewGuid(), Maintenant);
        var evaluations = new Mock<IEvaluationRepository>();
        evaluations.Setup(r => r.ObtenirParIdAsync(evaluation.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(evaluation);
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(Maintenant);
        var uow = new Mock<IUnitOfWork>();
        var handler = new ModifierEvaluationHandler(evaluations.Object, horloge.Object, uow.Object);

        await Assert.ThrowsAsync<DomainException>(() => handler.Handle(
            new ModifierEvaluationCommand(etablissementId, evaluation.Id, "Devoir n°1 bis", DateTime.UtcNow, null, null), CancellationToken.None));
    }
}
