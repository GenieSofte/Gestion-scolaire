using GenieSoft.Application.TypesIncident.Commands.CreerTypeIncident;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.TypesIncident;

public class CreerTypeIncidentHandlerTests
{
    [Fact]
    public async Task Handle_cree_un_type_incident_et_retourne_son_identifiant()
    {
        var types = new Mock<ITypeIncidentRepository>();
        var uow = new Mock<IUnitOfWork>();

        var handler = new CreerTypeIncidentHandler(types.Object, uow.Object);
        var commande = new CreerTypeIncidentCommand("BAGARRE", "Bagarre", false, Guid.NewGuid());

        var id = await handler.Handle(commande, CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
        types.Verify(t => t.Ajouter(It.IsAny<TypeIncident>()), Times.Once);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
