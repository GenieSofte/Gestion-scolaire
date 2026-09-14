using GenieSoft.Application.TypesFrais.Commands.CreerTypeFrais;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.TypesFrais;

public class CreerTypeFraisHandlerTests
{
    [Fact]
    public async Task Handle_cree_et_persiste_un_type_frais()
    {
        var repoMock = new Mock<ITypeFraisRepository>();
        var uowMock = new Mock<IUnitOfWork>();
        var handler = new CreerTypeFraisHandler(repoMock.Object, uowMock.Object);
        var commande = new CreerTypeFraisCommand("Frais de scolarité", "SCOLARITE", true, true, 50000m, false, Guid.NewGuid());

        var id = await handler.Handle(commande, CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
        repoMock.Verify(r => r.Ajouter(It.Is<Domain.Entities.TypeFrais>(t => t.Nom == "Frais de scolarité" && t.Id == id)), Times.Once);
        uowMock.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
