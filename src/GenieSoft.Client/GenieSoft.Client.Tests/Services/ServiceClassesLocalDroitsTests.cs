using System;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

[Collection("État applicatif statique séquentiel")]
public class ServiceClassesLocalDroitsTests : IDisposable
{
    public ServiceClassesLocalDroitsTests() => SessionUtilisateur.Fermer();

    public void Dispose() => SessionUtilisateur.Fermer();

    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;
    private static readonly ServiceClassesLocal Service = new();

    [Fact]
    public async Task CreerClasseAsync_sans_la_permission_est_refuse()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", []);

        var requete = new CreerClasseApiRequest("6ème A", Guid.NewGuid(), Guid.NewGuid(), CycleApi.College, TypeEnseignementApi.General, null, null, null);

        var ex = await Assert.ThrowsAsync<DomainException>(() => Service.CreerClasseAsync(requete, Ct));

        Assert.Equal("Vous n'avez pas le droit de créer une classe. Demandez à un administrateur de le faire.", ex.Message);
    }

    [Fact]
    public async Task ModifierClasseAsync_sans_la_permission_est_refuse()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", []);

        var requete = new ModifierClasseApiRequest("6ème A", CycleApi.College, 40, null);

        var ex = await Assert.ThrowsAsync<DomainException>(() => Service.ModifierClasseAsync(Guid.NewGuid(), requete, Ct));

        Assert.Equal("Vous n'avez pas le droit de modifier une classe. Demandez à un administrateur de le faire.", ex.Message);
    }
}
