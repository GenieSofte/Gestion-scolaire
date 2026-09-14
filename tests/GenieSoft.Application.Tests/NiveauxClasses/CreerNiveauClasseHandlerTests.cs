using GenieSoft.Application.NiveauxClasses.Commands.CreerNiveauClasse;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.NiveauxClasses;

public class CreerNiveauClasseHandlerTests
{
    [Fact]
    public async Task Handle_cree_un_niveau_de_classe_et_retourne_son_identifiant()
    {
        var etablissementId = Guid.NewGuid();
        var repo = new Mock<INiveauClasseRepository>();
        var uow = new Mock<IUnitOfWork>();
        var handler = new CreerNiveauClasseHandler(repo.Object, uow.Object);

        var id = await handler.Handle(
            new CreerNiveauClasseCommand(etablissementId, "6ème", Cycle.College),
            CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
        repo.Verify(r => r.Ajouter(It.IsAny<GenieSoft.Domain.Entities.NiveauClasse>()), Times.Once);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
