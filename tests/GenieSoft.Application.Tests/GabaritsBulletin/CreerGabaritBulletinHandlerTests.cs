using GenieSoft.Application.GabaritsBulletin.Commands.CreerGabaritBulletin;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.GabaritsBulletin;

public class CreerGabaritBulletinHandlerTests
{
    [Fact]
    public async Task Handle_cree_et_persiste_un_gabarit()
    {
        var repoMock = new Mock<IGabaritBulletinRepository>();
        var uowMock = new Mock<IUnitOfWork>();
        var handler = new CreerGabaritBulletinHandler(repoMock.Object, uowMock.Object);
        var etablissementId = Guid.NewGuid();
        var commande = new CreerGabaritBulletinCommand("Gabarit personnalisé", null, null, null, false, false, etablissementId, false);

        var id = await handler.Handle(commande, CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
        repoMock.Verify(r => r.Ajouter(It.Is<Domain.Entities.GabaritBulletin>(g => g.Nom == "Gabarit personnalisé" && g.Id == id)), Times.Once);
        uowMock.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
