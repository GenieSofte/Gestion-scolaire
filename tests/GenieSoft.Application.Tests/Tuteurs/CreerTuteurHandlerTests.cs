using GenieSoft.Application.Tuteurs.Commands.CreerTuteur;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Tuteurs;

public class CreerTuteurHandlerTests
{
    [Fact]
    public async Task Handle_cree_un_tuteur_et_retourne_son_identifiant()
    {
        var tuteurs = new Mock<ITuteurRepository>();
        var uow = new Mock<IUnitOfWork>();
        var handler = new CreerTuteurHandler(tuteurs.Object, uow.Object);
        var commande = new CreerTuteurCommand(Guid.NewGuid(), "Amadou", "Souley", "90112233", "Père", null, false);

        var id = await handler.Handle(commande, CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
        tuteurs.Verify(r => r.Ajouter(It.IsAny<Tuteur>()), Times.Once);
        uow.Verify(u => u.EnregistrerAsync(CancellationToken.None), Times.Once);
    }
}
