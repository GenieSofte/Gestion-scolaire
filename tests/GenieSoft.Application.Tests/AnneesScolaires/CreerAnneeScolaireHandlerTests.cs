using GenieSoft.Application.AnneesScolaires.Commands.CreerAnneeScolaire;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.AnneesScolaires;

public class CreerAnneeScolaireHandlerTests
{
    [Fact]
    public async Task Handle_cree_lannee_scolaire_et_retourne_son_identifiant()
    {
        var etablissementId = Guid.NewGuid();
        var repo = new Mock<IAnneeScolaireRepository>();
        var uow = new Mock<IUnitOfWork>();
        var handler = new CreerAnneeScolaireHandler(repo.Object, uow.Object);

        var debut = new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc);
        var fin = new DateTime(2027, 6, 30, 0, 0, 0, DateTimeKind.Utc);

        var id = await handler.Handle(
            new CreerAnneeScolaireCommand(etablissementId, "2026-2027", debut, fin),
            CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
        repo.Verify(r => r.Ajouter(It.IsAny<GenieSoft.Domain.Entities.AnneeScolaire>()), Times.Once);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
