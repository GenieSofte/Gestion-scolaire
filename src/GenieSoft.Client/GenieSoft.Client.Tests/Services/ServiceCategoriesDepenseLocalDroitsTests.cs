using System;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

[Collection("État applicatif statique séquentiel")]
public class ServiceCategoriesDepenseLocalDroitsTests : IDisposable
{
    public ServiceCategoriesDepenseLocalDroitsTests() => SessionUtilisateur.Fermer();

    public void Dispose() => SessionUtilisateur.Fermer();

    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;
    private static readonly ServiceCategoriesDepenseLocal Service = new();

    [Fact]
    public async Task CreerCategorieDepenseAsync_sans_la_permission_est_refuse()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", []);

        var ex = await Assert.ThrowsAsync<DomainException>(() =>
            Service.CreerCategorieDepenseAsync(new CreerCategorieDepenseApiRequest("Fournitures"), Ct));

        Assert.Equal("Vous n'avez pas le droit de créer une catégorie de dépense. Demandez à un administrateur de le faire.", ex.Message);
    }

    [Fact]
    public async Task ArchiverCategorieDepenseAsync_sans_la_permission_est_refuse()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", []);

        var ex = await Assert.ThrowsAsync<DomainException>(() => Service.ArchiverCategorieDepenseAsync(Guid.NewGuid(), Ct));

        Assert.Equal("Vous n'avez pas le droit d'archiver une catégorie de dépense. Demandez à un administrateur de le faire.", ex.Message);
    }
}
