using System;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Data;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

[Collection("État applicatif statique séquentiel")]
public class ServiceClassesLocalDroitsTests : IDisposable
{
    public ServiceClassesLocalDroitsTests() => SessionUtilisateur.Fermer();

    public void Dispose() => SessionUtilisateur.Fermer();

    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;
    private static readonly ServiceClassesLocal Service = new();

    private static async Task<Classe> LireAsync(Guid id)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        return await contexte.Classes.SingleAsync(c => c.Id == id, Ct);
    }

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

    [Fact]
    public async Task ArchiverClasseAsync_sans_la_permission_est_refuse()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", []);

        var ex = await Assert.ThrowsAsync<DomainException>(() => Service.ArchiverClasseAsync(Guid.NewGuid(), Ct));

        Assert.Equal("Vous n'avez pas le droit d'archiver une classe. Demandez à un administrateur de le faire.", ex.Message);
    }

    [Fact]
    public async Task ReactiverClasseAsync_sans_la_permission_est_refuse()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", []);

        var ex = await Assert.ThrowsAsync<DomainException>(() => Service.ReactiverClasseAsync(Guid.NewGuid(), Ct));

        Assert.Equal("Vous n'avez pas le droit de réactiver une classe. Demandez à un administrateur de le faire.", ex.Message);
    }

    [Fact]
    public async Task CreerClasseAsync_conserve_la_salle_habituelle_saisie()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", [CodesPermission.ClasseCreer]);

        var requete = new CreerClasseApiRequest("6ème A", Guid.NewGuid(), Guid.NewGuid(), CycleApi.College, TypeEnseignementApi.General, null, 40, "Salle 4");
        var classeId = await Service.CreerClasseAsync(requete, Ct);

        Assert.Equal("Salle 4", (await LireAsync(classeId)).Salle);
    }

    [Fact]
    public async Task Archiver_puis_reactiver_avec_le_droit_fait_lallerretour_correct()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", [CodesPermission.ClasseCreer, CodesPermission.ClasseArchiver]);

        var requete = new CreerClasseApiRequest("6ème A", Guid.NewGuid(), Guid.NewGuid(), CycleApi.College, TypeEnseignementApi.General, null, null, null);
        var classeId = await Service.CreerClasseAsync(requete, Ct);
        Assert.False((await LireAsync(classeId)).EstSupprime);

        await Service.ArchiverClasseAsync(classeId, Ct);
        Assert.True((await LireAsync(classeId)).EstSupprime);

        await Service.ReactiverClasseAsync(classeId, Ct);
        var classe = await LireAsync(classeId);
        Assert.False(classe.EstSupprime);
        Assert.Null(classe.SupprimeParId);
    }
}
