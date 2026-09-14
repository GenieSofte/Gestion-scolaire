using GenieSoft.Application.StatutsEnseignants.Commands.CreerStatutEnseignant;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.StatutsEnseignants;

public class CreerStatutEnseignantHandlerTests
{
    [Fact]
    public async Task Handle_cree_un_statut_enseignant_et_retourne_son_identifiant()
    {
        var repo = new Mock<IStatutEnseignantRepository>();
        var uow = new Mock<IUnitOfWork>();
        var handler = new CreerStatutEnseignantHandler(repo.Object, uow.Object);

        var id = await handler.Handle(
            new CreerStatutEnseignantCommand("TITULAIRE", "Titulaire", true, null),
            CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
        repo.Verify(r => r.Ajouter(It.IsAny<GenieSoft.Domain.Entities.StatutEnseignant>()), Times.Once);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
