using GenieSoft.Application.TypesSanction.Commands.CreerTypeSanction;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;

namespace GenieSoft.Application.Tests.TypesSanction;

public class CreerTypeSanctionHandlerTests
{
    [Fact]
    public async Task Handle_cree_un_type_sanction_et_retourne_son_identifiant()
    {
        var types = new Mock<ITypeSanctionRepository>();
        var uow = new Mock<IUnitOfWork>();

        var handler = new CreerTypeSanctionHandler(types.Object, uow.Object);
        var commande = new CreerTypeSanctionCommand("AVERTISSEMENT", "Avertissement", false, Guid.NewGuid());

        var id = await handler.Handle(commande, CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
        types.Verify(t => t.Ajouter(It.IsAny<TypeSanction>()), Times.Once);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
