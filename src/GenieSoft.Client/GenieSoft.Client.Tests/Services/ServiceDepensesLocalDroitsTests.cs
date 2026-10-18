using System;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

[Collection("État applicatif statique séquentiel")]
public class ServiceDepensesLocalDroitsTests : IDisposable
{
    public ServiceDepensesLocalDroitsTests() => SessionUtilisateur.Fermer();

    public void Dispose() => SessionUtilisateur.Fermer();

    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;
    private static readonly ServiceDepensesLocal Service = new();

    [Fact]
    public async Task CreerDepenseAsync_sans_la_permission_est_refuse()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", []);

        var requete = new CreerDepenseApiRequest(Guid.NewGuid(), Guid.NewGuid(), 10000m, DateTime.UtcNow, "Fournisseur Test", null, null, null);

        var ex = await Assert.ThrowsAsync<DomainException>(() => Service.CreerDepenseAsync(requete, Ct));

        Assert.Equal("Vous n'avez pas le droit de créer une dépense. Demandez à un administrateur de le faire.", ex.Message);
    }

    [Fact]
    public async Task AnnulerDepenseAsync_sans_la_permission_est_refuse()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", []);

        var ex = await Assert.ThrowsAsync<DomainException>(() => Service.AnnulerDepenseAsync(Guid.NewGuid(), "Erreur de saisie", Ct));

        Assert.Equal("Vous n'avez pas le droit d'annuler une dépense. Demandez à un administrateur de le faire.", ex.Message);
    }
}
