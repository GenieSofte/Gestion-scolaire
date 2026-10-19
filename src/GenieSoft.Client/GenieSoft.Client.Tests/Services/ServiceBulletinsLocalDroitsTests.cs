using System;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

[Collection("État applicatif statique séquentiel")]
public class ServiceBulletinsLocalDroitsTests : IDisposable
{
    public ServiceBulletinsLocalDroitsTests() => SessionUtilisateur.Fermer();

    public void Dispose() => SessionUtilisateur.Fermer();

    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;
    private static readonly ServiceBulletinsLocal Service = new();

    [Fact]
    public async Task PublierBulletinAsync_sans_la_permission_est_refuse()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", []);

        var ex = await Assert.ThrowsAsync<DomainException>(() => Service.PublierBulletinAsync(Guid.NewGuid(), null, null, Ct));

        Assert.Equal("Vous n'avez pas le droit de publier un bulletin. Demandez à un administrateur de le faire.", ex.Message);
    }
}
