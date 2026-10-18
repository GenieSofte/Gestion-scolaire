using System;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

[Collection("État applicatif statique séquentiel")]
public class ServiceModesPaiementLocalDroitsTests : IDisposable
{
    public ServiceModesPaiementLocalDroitsTests() => SessionUtilisateur.Fermer();

    public void Dispose() => SessionUtilisateur.Fermer();

    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;
    private static readonly ServiceModesPaiementLocal Service = new();

    [Fact]
    public async Task CreerModePaiementAsync_sans_la_permission_est_refuse()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", []);

        var ex = await Assert.ThrowsAsync<DomainException>(() =>
            Service.CreerModePaiementAsync(new CreerModePaiementApiRequest("MOBILE", "Paiement mobile"), Ct));

        Assert.Equal("Vous n'avez pas le droit de créer un mode de paiement. Demandez à un administrateur de le faire.", ex.Message);
    }

    [Fact]
    public async Task ArchiverModePaiementAsync_sans_la_permission_est_refuse()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", []);

        var ex = await Assert.ThrowsAsync<DomainException>(() => Service.ArchiverModePaiementAsync(Guid.NewGuid(), Ct));

        Assert.Equal("Vous n'avez pas le droit d'archiver un mode de paiement. Demandez à un administrateur de le faire.", ex.Message);
    }
}
