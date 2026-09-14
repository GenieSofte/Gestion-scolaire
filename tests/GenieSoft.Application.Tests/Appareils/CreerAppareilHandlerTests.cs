using GenieSoft.Application.Appareils.Commands.CreerAppareil;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Appareils;

public class CreerAppareilHandlerTests
{
    [Fact]
    public async Task Handle_cree_et_persiste_un_appareil()
    {
        var repoMock = new Mock<IAppareilRepository>();
        var uowMock = new Mock<IUnitOfWork>();
        var handler = new CreerAppareilHandler(repoMock.Object, uowMock.Object);
        var commande = new CreerAppareilCommand(Guid.NewGuid(), "Tablette Direction", "android");

        var id = await handler.Handle(commande, CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
        repoMock.Verify(r => r.Ajouter(It.Is<Domain.Entities.Appareil>(a => a.NomAppareil == "Tablette Direction" && a.Id == id)), Times.Once);
        uowMock.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
