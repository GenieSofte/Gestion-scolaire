using GenieSoft.Application.TypesFilieres.Commands.CreerTypeFiliere;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.TypesFilieres;

public class CreerTypeFiliereHandlerTests
{
    [Fact]
    public async Task Handle_cree_un_type_filiere_et_retourne_son_identifiant()
    {
        var repo = new Mock<ITypeFiliereRepository>();
        var uow = new Mock<IUnitOfWork>();
        var handler = new CreerTypeFiliereHandler(repo.Object, uow.Object);

        var id = await handler.Handle(
            new CreerTypeFiliereCommand("SERIE_C", "Série C", true, null),
            CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
        repo.Verify(r => r.Ajouter(It.IsAny<GenieSoft.Domain.Entities.TypeFiliere>()), Times.Once);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
