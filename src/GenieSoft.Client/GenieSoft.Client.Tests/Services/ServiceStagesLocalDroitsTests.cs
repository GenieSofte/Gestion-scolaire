using System;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

[Collection("État applicatif statique séquentiel")]
public class ServiceStagesLocalDroitsTests : IDisposable
{
    public ServiceStagesLocalDroitsTests() => SessionUtilisateur.Fermer();

    public void Dispose() => SessionUtilisateur.Fermer();

    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;
    private static readonly ServiceStagesLocal Service = new();

    [Fact]
    public async Task CreerStageAsync_sans_la_permission_est_refuse()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", []);

        var requete = new CreerStageApiRequest(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Entreprise Test", null, "Thème test",
            Guid.NewGuid(), "Maître de stage", null, null, new DateTime(2026, 1, 5), new DateTime(2026, 2, 5));

        var ex = await Assert.ThrowsAsync<DomainException>(() => Service.CreerStageAsync(requete, Ct));

        Assert.Equal("Vous n'avez pas le droit de créer un stage. Demandez à un administrateur de le faire.", ex.Message);
    }

    [Fact]
    public async Task ModifierStageAsync_sans_la_permission_est_refuse()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", []);

        var requete = new ModifierStageApiRequest(
            "Entreprise Test", null, "Thème test", Guid.NewGuid(), "Maître de stage", null, null,
            new DateTime(2026, 1, 5), new DateTime(2026, 2, 5), null, null);

        var ex = await Assert.ThrowsAsync<DomainException>(() => Service.ModifierStageAsync(Guid.NewGuid(), requete, Ct));

        Assert.Equal("Vous n'avez pas le droit de modifier un stage. Demandez à un administrateur de le faire.", ex.Message);
    }

    [Fact]
    public async Task ArchiverStageAsync_sans_la_permission_est_refuse()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", []);

        var ex = await Assert.ThrowsAsync<DomainException>(() => Service.ArchiverStageAsync(Guid.NewGuid(), Ct));

        Assert.Equal("Vous n'avez pas le droit d'archiver un stage. Demandez à un administrateur de le faire.", ex.Message);
    }

    [Fact]
    public async Task ReactiverStageAsync_sans_la_permission_est_refuse()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", []);

        var ex = await Assert.ThrowsAsync<DomainException>(() => Service.ReactiverStageAsync(Guid.NewGuid(), Ct));

        Assert.Equal("Vous n'avez pas le droit de réactiver un stage. Demandez à un administrateur de le faire.", ex.Message);
    }
}
