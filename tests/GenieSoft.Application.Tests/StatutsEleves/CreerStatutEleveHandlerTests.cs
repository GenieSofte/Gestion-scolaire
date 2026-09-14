using GenieSoft.Application.StatutsEleves.Commands.CreerStatutEleve;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.StatutsEleves;

public class CreerStatutEleveHandlerTests
{
    [Fact]
    public async Task Handle_cree_un_statut_eleve_et_retourne_son_identifiant()
    {
        var repo = new Mock<IStatutEleveRepository>();
        var uow = new Mock<IUnitOfWork>();
        var handler = new CreerStatutEleveHandler(repo.Object, uow.Object);

        var id = await handler.Handle(
            new CreerStatutEleveCommand("INSCRIT", "Inscrit", true, null),
            CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
        repo.Verify(r => r.Ajouter(It.IsAny<GenieSoft.Domain.Entities.StatutEleve>()), Times.Once);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
