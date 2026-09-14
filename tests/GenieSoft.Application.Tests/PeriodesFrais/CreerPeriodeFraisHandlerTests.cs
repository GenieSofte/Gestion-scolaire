using GenieSoft.Application.PeriodesFrais.Commands.CreerPeriodeFrais;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.PeriodesFrais;

public class CreerPeriodeFraisHandlerTests
{
    [Fact]
    public async Task Handle_cree_et_persiste_une_periode_frais()
    {
        var repoMock = new Mock<IPeriodeFraisRepository>();
        var uowMock = new Mock<IUnitOfWork>();
        var handler = new CreerPeriodeFraisHandler(repoMock.Object, uowMock.Object);
        var commande = new CreerPeriodeFraisCommand("TRIM1", "Trimestre 1", false, Guid.NewGuid());

        var id = await handler.Handle(commande, CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
        repoMock.Verify(r => r.Ajouter(It.Is<Domain.Entities.PeriodeFrais>(p => p.Code == "TRIM1" && p.Id == id)), Times.Once);
        uowMock.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
