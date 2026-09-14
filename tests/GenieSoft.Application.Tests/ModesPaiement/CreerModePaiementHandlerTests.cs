using GenieSoft.Application.ModesPaiement.Commands.CreerModePaiement;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.ModesPaiement;

public class CreerModePaiementHandlerTests
{
    [Fact]
    public async Task Handle_cree_et_persiste_un_mode_paiement()
    {
        var repoMock = new Mock<IModePaiementRepository>();
        var uowMock = new Mock<IUnitOfWork>();
        var handler = new CreerModePaiementHandler(repoMock.Object, uowMock.Object);
        var commande = new CreerModePaiementCommand("ESPECES", "Espèces", false, Guid.NewGuid());

        var id = await handler.Handle(commande, CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
        repoMock.Verify(r => r.Ajouter(It.Is<Domain.Entities.ModePaiement>(m => m.Code == "ESPECES" && m.Id == id)), Times.Once);
        uowMock.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
