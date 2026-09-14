using GenieSoft.Application.TypesEvaluation.Commands.CreerTypeEvaluation;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.TypesEvaluation;

public class CreerTypeEvaluationHandlerTests
{
    [Fact]
    public async Task Handle_cree_un_type_devaluation_et_retourne_son_identifiant()
    {
        var repo = new Mock<ITypeEvaluationRepository>();
        var uow = new Mock<IUnitOfWork>();
        var handler = new CreerTypeEvaluationHandler(repo.Object, uow.Object);

        var id = await handler.Handle(
            new CreerTypeEvaluationCommand("DEVOIR", "Devoir", true, null),
            CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
        repo.Verify(r => r.Ajouter(It.IsAny<GenieSoft.Domain.Entities.TypeEvaluation>()), Times.Once);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
