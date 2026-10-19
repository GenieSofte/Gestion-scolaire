using System;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

[Collection("État applicatif statique séquentiel")]
public class ServiceInscriptionsLocalDroitsTests : IDisposable
{
    public ServiceInscriptionsLocalDroitsTests() => SessionUtilisateur.Fermer();

    public void Dispose() => SessionUtilisateur.Fermer();

    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;
    private static readonly ServiceInscriptionsLocal Service = new();

    [Fact]
    public async Task CreerInscriptionAsync_sans_la_permission_est_refuse()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", []);

        var requete = new CreerInscriptionApiRequest(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), TypeInscriptionApi.Nouvelle);

        var ex = await Assert.ThrowsAsync<DomainException>(() => Service.CreerInscriptionAsync(requete, Ct));

        Assert.Equal("Vous n'avez pas le droit de créer une inscription. Demandez à un administrateur de le faire.", ex.Message);
    }
}
