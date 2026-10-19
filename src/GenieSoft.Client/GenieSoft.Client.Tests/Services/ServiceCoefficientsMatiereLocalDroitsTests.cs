using System;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

[Collection("État applicatif statique séquentiel")]
public class ServiceCoefficientsMatiereLocalDroitsTests : IDisposable
{
    public ServiceCoefficientsMatiereLocalDroitsTests() => SessionUtilisateur.Fermer();

    public void Dispose() => SessionUtilisateur.Fermer();

    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;
    private static readonly ServiceCoefficientsMatiereLocal Service = new();

    [Fact]
    public async Task CreerCoefficientAsync_sans_la_permission_est_refuse()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", []);

        var requete = new CreerCoefficientMatiereApiRequest(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 2m);

        var ex = await Assert.ThrowsAsync<DomainException>(() => Service.CreerCoefficientAsync(requete, Ct));

        Assert.Equal("Vous n'avez pas le droit de créer un coefficient de matière. Demandez à un administrateur de le faire.", ex.Message);
    }
}
