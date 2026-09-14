using GenieSoft.Application.BaremesNotation.Commands.CreerBaremeNotation;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.BaremesNotation;

public class CreerBaremeNotationHandlerTests
{
    [Fact]
    public async Task Handle_cree_un_bareme_de_notation_et_retourne_son_identifiant()
    {
        var repo = new Mock<IBaremeNotationRepository>();
        var uow = new Mock<IUnitOfWork>();
        var handler = new CreerBaremeNotationHandler(repo.Object, uow.Object);

        var id = await handler.Handle(
            new CreerBaremeNotationCommand(20, true, null, "0.5"),
            CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
        repo.Verify(r => r.Ajouter(It.IsAny<GenieSoft.Domain.Entities.BaremeNotation>()), Times.Once);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
