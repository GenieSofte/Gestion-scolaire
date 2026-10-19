using System;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

[Collection("État applicatif statique séquentiel")]
public class ServiceCreneauxEdtLocalDroitsTests : IDisposable
{
    public ServiceCreneauxEdtLocalDroitsTests() => SessionUtilisateur.Fermer();

    public void Dispose() => SessionUtilisateur.Fermer();

    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;
    private static readonly ServiceCreneauxEdtLocal Service = new();

    [Fact]
    public async Task CreerCreneauAsync_sans_la_permission_est_refuse()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", []);

        var requete = new CreerCreneauApiRequest(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            1, new TimeSpan(8, 0, 0), new TimeSpan(9, 0, 0), null);

        var ex = await Assert.ThrowsAsync<DomainException>(() => Service.CreerCreneauAsync(requete, Ct));

        Assert.Equal("Vous n'avez pas le droit de créer un créneau. Demandez à un administrateur de le faire.", ex.Message);
    }

    [Fact]
    public async Task ModifierCreneauAsync_sans_la_permission_est_refuse()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", []);

        var requete = new ModifierCreneauApiRequest(Guid.NewGuid(), Guid.NewGuid(), 1, new TimeSpan(8, 0, 0), new TimeSpan(9, 0, 0), null);

        var ex = await Assert.ThrowsAsync<DomainException>(() => Service.ModifierCreneauAsync(Guid.NewGuid(), requete, Ct));

        Assert.Equal("Vous n'avez pas le droit de modifier un créneau. Demandez à un administrateur de le faire.", ex.Message);
    }

    [Fact]
    public async Task ArchiverCreneauAsync_sans_la_permission_est_refuse()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", []);

        var ex = await Assert.ThrowsAsync<DomainException>(() => Service.ArchiverCreneauAsync(Guid.NewGuid(), Ct));

        Assert.Equal("Vous n'avez pas le droit d'archiver un créneau. Demandez à un administrateur de le faire.", ex.Message);
    }
}
