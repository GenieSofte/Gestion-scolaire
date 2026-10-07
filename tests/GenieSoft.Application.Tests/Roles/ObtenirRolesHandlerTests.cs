using GenieSoft.Application.Roles.Queries.ObtenirRoles;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Roles;

public class ObtenirRolesHandlerTests
{
    [Fact]
    public async Task Handle_retourne_les_roles_disponibles_pour_letablissement()
    {
        var etablissementId = Guid.NewGuid();
        var roleAdmin = new Role("ADMINISTRATEUR", "Administrateur", true, null);
        var roleEnseignant = new Role("ENSEIGNANT", "Enseignant", true, null);

        var roles = new Mock<IRoleRepository>();
        roles.Setup(r => r.ObtenirDisponiblesAsync(etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([roleAdmin, roleEnseignant]);

        var handler = new ObtenirRolesHandler(roles.Object);

        var resultat = await handler.Handle(new ObtenirRolesQuery(etablissementId), CancellationToken.None);

        Assert.Equal(2, resultat.Count);
        Assert.Contains(resultat, r => r.Code == "ADMINISTRATEUR");
        Assert.Contains(resultat, r => r.Code == "ENSEIGNANT");
    }
}
