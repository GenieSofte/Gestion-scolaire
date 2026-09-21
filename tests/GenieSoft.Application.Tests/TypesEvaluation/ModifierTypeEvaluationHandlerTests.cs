using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.TypesEvaluation.Commands.ModifierTypeEvaluation;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.TypesEvaluation;

public class ModifierTypeEvaluationHandlerTests
{
    [Fact]
    public async Task Handle_modifie_le_type_d_evaluation_existant()
    {
        var etablissementId = Guid.NewGuid();
        var type = new TypeEvaluation("TP", "Travaux pratiques", systeme: false, etablissementId);
        var repo = new Mock<ITypeEvaluationRepository>();
        repo.Setup(r => r.ObtenirParIdAsync(type.Id, It.IsAny<CancellationToken>())).ReturnsAsync(type);
        var horloge = new Mock<IDateTimeProvider>();
        horloge.SetupGet(h => h.Maintenant).Returns(DateTime.UtcNow);
        var uow = new Mock<IUnitOfWork>();
        var handler = new ModifierTypeEvaluationHandler(repo.Object, horloge.Object, uow.Object);

        await handler.Handle(new ModifierTypeEvaluationCommand(etablissementId, type.Id, "TP2", "Travaux pratiques (v2)"), CancellationToken.None);

        Assert.Equal("TP2", type.Code);
        Assert.Equal("Travaux pratiques (v2)", type.Libelle);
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
        var handler = new ModifierTypeEvaluationHandler(repo.Object, horloge.Object, uow.Object);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() =>
            handler.Handle(new ModifierTypeEvaluationCommand(etablissementId, Guid.NewGuid(), "TP", "Travaux pratiques"), CancellationToken.None));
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
        var handler = new ModifierTypeEvaluationHandler(repo.Object, horloge.Object, uow.Object);

        // Le type système a EtablissementId==null, qui ne peut jamais égaler
        // etablissementId (un Guid réel) : la vérification d'appartenance de
        // l'établissement rejette donc ce cas avant même d'atteindre la garde
        // Systeme du domaine.
        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() =>
            handler.Handle(new ModifierTypeEvaluationCommand(etablissementId, type.Id, "DEVOIR2", "Devoir 2"), CancellationToken.None));
    }

    [Fact]
    public async Task Handle_leve_une_exception_si_le_type_appartient_a_un_autre_etablissement()
    {
        var etablissementId = Guid.NewGuid();
        var autreEtablissementId = Guid.NewGuid();
        var type = new TypeEvaluation("TP", "Travaux pratiques", systeme: false, autreEtablissementId);
        var repo = new Mock<ITypeEvaluationRepository>();
        repo.Setup(r => r.ObtenirParIdAsync(type.Id, It.IsAny<CancellationToken>())).ReturnsAsync(type);
        var horloge = new Mock<IDateTimeProvider>();
        var uow = new Mock<IUnitOfWork>();
        var handler = new ModifierTypeEvaluationHandler(repo.Object, horloge.Object, uow.Object);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() =>
            handler.Handle(new ModifierTypeEvaluationCommand(etablissementId, type.Id, "TP2", "Travaux pratiques"), CancellationToken.None));
    }
}
