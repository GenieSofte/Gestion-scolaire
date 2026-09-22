using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.TypesEvaluation.Commands.ArchiverTypeEvaluation;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.TypesEvaluation;

public class ArchiverTypeEvaluationHandlerTests
{
    [Fact]
    public async Task Handle_archive_le_type_d_evaluation_existant()
    {
        var etablissementId = Guid.NewGuid();
        var utilisateurId = Guid.NewGuid();
        var type = new TypeEvaluation("TP", "Travaux pratiques", systeme: false, etablissementId);
        var repo = new Mock<ITypeEvaluationRepository>();
        repo.Setup(r => r.ObtenirParIdAsync(type.Id, It.IsAny<CancellationToken>())).ReturnsAsync(type);
        var horloge = new Mock<IDateTimeProvider>();
        horloge.SetupGet(h => h.Maintenant).Returns(DateTime.UtcNow);
        var uow = new Mock<IUnitOfWork>();
        var handler = new ArchiverTypeEvaluationHandler(repo.Object, horloge.Object, uow.Object);

        await handler.Handle(new ArchiverTypeEvaluationCommand(etablissementId, type.Id, utilisateurId), CancellationToken.None);

        Assert.True(type.EstSupprime);
        Assert.Equal(utilisateurId, type.SupprimeParId);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_leve_une_exception_si_le_type_est_introuvable()
    {
        var etablissementId = Guid.NewGuid();
        var repo = new Mock<ITypeEvaluationRepository>();
        repo.Setup(r => r.ObtenirParIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync((TypeEvaluation?)null);
        var horloge = new Mock<IDateTimeProvider>();
        var uow = new Mock<IUnitOfWork>();
        var handler = new ArchiverTypeEvaluationHandler(repo.Object, horloge.Object, uow.Object);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() =>
            handler.Handle(new ArchiverTypeEvaluationCommand(etablissementId, Guid.NewGuid(), null), CancellationToken.None));
    }

    [Fact]
    public async Task Handle_leve_une_exception_pour_un_type_systeme()
    {
        var etablissementId = Guid.NewGuid();
        var type = new TypeEvaluation("DEVOIR", "Devoir", systeme: true, etablissementId: null);
        var repo = new Mock<ITypeEvaluationRepository>();
        repo.Setup(r => r.ObtenirParIdAsync(type.Id, It.IsAny<CancellationToken>())).ReturnsAsync(type);
        var horloge = new Mock<IDateTimeProvider>();
        var uow = new Mock<IUnitOfWork>();
        var handler = new ArchiverTypeEvaluationHandler(repo.Object, horloge.Object, uow.Object);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() =>
            handler.Handle(new ArchiverTypeEvaluationCommand(etablissementId, type.Id, null), CancellationToken.None));
    }
}
