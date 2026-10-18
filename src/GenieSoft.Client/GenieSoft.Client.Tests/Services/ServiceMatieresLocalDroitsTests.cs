using System;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

[Collection("État applicatif statique séquentiel")]
public class ServiceMatieresLocalDroitsTests : IDisposable
{
    public ServiceMatieresLocalDroitsTests() => SessionUtilisateur.Fermer();

    public void Dispose() => SessionUtilisateur.Fermer();

    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;
    private static readonly ServiceMatieresLocal Service = new();

    [Fact]
    public async Task CreerMatiereAsync_sans_la_permission_est_refuse()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", []);

        var ex = await Assert.ThrowsAsync<DomainException>(() =>
            Service.CreerMatiereAsync(new CreerMatiereApiRequest("Mathématiques", "MATH"), Ct));

        Assert.Equal("Vous n'avez pas le droit de créer une matière. Demandez à un administrateur de le faire.", ex.Message);
    }

    [Fact]
    public async Task ModifierMatiereAsync_sans_la_permission_est_refuse()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", []);

        var ex = await Assert.ThrowsAsync<DomainException>(() =>
            Service.ModifierMatiereAsync(Guid.NewGuid(), new ModifierMatiereApiRequest("Mathématiques", "MATH"), Ct));

        Assert.Equal("Vous n'avez pas le droit de modifier une matière. Demandez à un administrateur de le faire.", ex.Message);
    }

    [Fact]
    public async Task ArchiverMatiereAsync_sans_la_permission_est_refuse()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", []);

        var ex = await Assert.ThrowsAsync<DomainException>(() => Service.ArchiverMatiereAsync(Guid.NewGuid(), Ct));

        Assert.Equal("Vous n'avez pas le droit d'archiver une matière. Demandez à un administrateur de le faire.", ex.Message);
    }
}
