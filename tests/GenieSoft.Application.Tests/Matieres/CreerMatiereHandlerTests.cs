// backend/tests/GenieSoft.Application.Tests/Matieres/CreerMatiereHandlerTests.cs
using GenieSoft.Application.Matieres.Commands.CreerMatiere;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Matieres;

public class CreerMatiereHandlerTests
{
    [Fact]
    public async Task Handle_cree_une_matiere_et_retourne_son_identifiant()
    {
        var etablissementId = Guid.NewGuid();
        var repo = new Mock<IMatiereRepository>();
        var uow = new Mock<IUnitOfWork>();
        var handler = new CreerMatiereHandler(repo.Object, uow.Object);

        var id = await handler.Handle(
            new CreerMatiereCommand(etablissementId, "Mathématiques", "MATH"),
            CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
        repo.Verify(r => r.Ajouter(It.IsAny<GenieSoft.Domain.Entities.Matiere>()), Times.Once);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
