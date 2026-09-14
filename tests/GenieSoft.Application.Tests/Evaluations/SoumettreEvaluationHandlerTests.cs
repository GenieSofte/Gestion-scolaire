using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.Evaluations.Commands.SoumettreEvaluation;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Evaluations;

public class SoumettreEvaluationHandlerTests
{
    private static readonly DateTime Maintenant = new(2026, 9, 5, 10, 0, 0, DateTimeKind.Utc);

    private static Evaluation CreerEvaluationBrouillon(Guid etablissementId) => new(
        etablissementId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
        "Devoir n°1", new DateTime(2026, 9, 10, 0, 0, 0, DateTimeKind.Utc));

    [Fact]
    public async Task Handle_soumet_une_evaluation_en_brouillon()
    {
        var etablissementId = Guid.NewGuid();
        var evaluation = CreerEvaluationBrouillon(etablissementId);
        var evaluations = new Mock<IEvaluationRepository>();
        evaluations.Setup(r => r.ObtenirParIdAsync(evaluation.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(evaluation);
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(Maintenant);
        var uow = new Mock<IUnitOfWork>();
        var handler = new SoumettreEvaluationHandler(evaluations.Object, horloge.Object, uow.Object);
        var soumisPar = Guid.NewGuid();

        await handler.Handle(new SoumettreEvaluationCommand(etablissementId, evaluation.Id, soumisPar), CancellationToken.None);

        Assert.Equal(StatutEvaluation.Soumise, evaluation.Statut);
        Assert.Equal(soumisPar, evaluation.SoumisPar);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_levaluation_nappartient_pas_a_letablissement()
    {
        var etablissementId = Guid.NewGuid();
        var evaluationId = Guid.NewGuid();
        var evaluations = new Mock<IEvaluationRepository>();
        evaluations.Setup(r => r.ObtenirParIdAsync(evaluationId, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync((Evaluation?)null);
        var horloge = new Mock<IDateTimeProvider>();
        var uow = new Mock<IUnitOfWork>();
        var handler = new SoumettreEvaluationHandler(evaluations.Object, horloge.Object, uow.Object);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(
            new SoumettreEvaluationCommand(etablissementId, evaluationId, Guid.NewGuid()), CancellationToken.None));
    }

    [Fact]
    public async Task Handle_propage_le_DomainException_si_levaluation_nest_pas_en_brouillon()
    {
        var etablissementId = Guid.NewGuid();
        var evaluation = CreerEvaluationBrouillon(etablissementId);
        evaluation.Soumettre(Guid.NewGuid(), Maintenant);
        var evaluations = new Mock<IEvaluationRepository>();
        evaluations.Setup(r => r.ObtenirParIdAsync(evaluation.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(evaluation);
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(Maintenant);
        var uow = new Mock<IUnitOfWork>();
        var handler = new SoumettreEvaluationHandler(evaluations.Object, horloge.Object, uow.Object);

        await Assert.ThrowsAsync<DomainException>(() => handler.Handle(
            new SoumettreEvaluationCommand(etablissementId, evaluation.Id, Guid.NewGuid()), CancellationToken.None));
    }
}
