using System;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

[Collection("État applicatif statique séquentiel")]
public class ServiceEcheanciersLocalDroitsTests : IDisposable
{
    public ServiceEcheanciersLocalDroitsTests() => SessionUtilisateur.Fermer();

    public void Dispose() => SessionUtilisateur.Fermer();

    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;
    private static readonly ServiceEcheanciersLocal Service = new();

    [Fact]
    public async Task CreerEcheancierAsync_sans_la_permission_est_refuse()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", []);

        var requete = new CreerEcheancierApiRequest(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 25000m, null);

        var ex = await Assert.ThrowsAsync<DomainException>(() => Service.CreerEcheancierAsync(requete, Ct));

        Assert.Equal("Vous n'avez pas le droit de créer un échéancier. Demandez à un administrateur de le faire.", ex.Message);
    }

    [Fact]
    public async Task ModifierEcheancierAsync_sans_la_permission_est_refuse()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", []);

        var requete = new ModifierEcheancierApiRequest(25000m, null);

        var ex = await Assert.ThrowsAsync<DomainException>(() => Service.ModifierEcheancierAsync(Guid.NewGuid(), requete, Ct));

        Assert.Equal("Vous n'avez pas le droit de modifier un échéancier. Demandez à un administrateur de le faire.", ex.Message);
    }

    [Fact]
    public async Task CreerEcheanciersAsync_sans_la_permission_est_refuse()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", []);

        var requete = new CreerEcheanciersApiRequest(Guid.NewGuid(), Guid.NewGuid(), 25000m, [new PeriodeEcheanceApiRequest(Guid.NewGuid(), null)]);

        var ex = await Assert.ThrowsAsync<DomainException>(() => Service.CreerEcheanciersAsync(requete, Ct));

        Assert.Equal("Vous n'avez pas le droit d'assigner des frais sur plusieurs périodes. Demandez à un administrateur de le faire.", ex.Message);
    }
}
