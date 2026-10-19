using System;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

[Collection("État applicatif statique séquentiel")]
public class ServiceDocumentsGeneresLocalDroitsTests : IDisposable
{
    public ServiceDocumentsGeneresLocalDroitsTests() => SessionUtilisateur.Fermer();

    public void Dispose() => SessionUtilisateur.Fermer();

    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;
    private static readonly ServiceDocumentsGeneresLocal Service = new();

    [Fact]
    public async Task CreerDocumentGenereAsync_sans_la_permission_est_refuse()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", []);

        var ex = await Assert.ThrowsAsync<DomainException>(() =>
            Service.CreerDocumentGenereAsync(new CreerDocumentGenereApiRequest(Guid.NewGuid(), "attestation_scolarite"), Ct));

        Assert.Equal("Vous n'avez pas le droit de créer un document généré. Demandez à un administrateur de le faire.", ex.Message);
    }

    [Fact]
    public async Task SupprimerDocumentGenereAsync_sans_la_permission_est_refuse()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", []);

        var ex = await Assert.ThrowsAsync<DomainException>(() => Service.SupprimerDocumentGenereAsync(Guid.NewGuid(), Ct));

        Assert.Equal("Vous n'avez pas le droit de supprimer un document généré. Demandez à un administrateur de le faire.", ex.Message);
    }
}
