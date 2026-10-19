using System;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

[Collection("État applicatif statique séquentiel")]
public class ServiceSessionsExamenLocalDroitsTests : IDisposable
{
    public ServiceSessionsExamenLocalDroitsTests() => SessionUtilisateur.Fermer();

    public void Dispose() => SessionUtilisateur.Fermer();

    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;
    private static readonly ServiceSessionsExamenLocal Service = new();

    [Fact]
    public async Task CreerSessionExamenAsync_sans_la_permission_est_refuse()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", []);

        var requete = new CreerSessionExamenApiRequest(TypeExamenApi.Bepc, Guid.NewGuid(), [Guid.NewGuid()]);

        var ex = await Assert.ThrowsAsync<DomainException>(() => Service.CreerSessionExamenAsync(requete, Ct));

        Assert.Equal("Vous n'avez pas le droit de créer une session d'examen. Demandez à un administrateur de le faire.", ex.Message);
    }

    [Fact]
    public async Task ExporterListeCandidatsAsync_sans_la_permission_est_refuse()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", []);

        var ex = await Assert.ThrowsAsync<DomainException>(() => Service.ExporterListeCandidatsAsync(Guid.NewGuid(), Ct));

        Assert.Equal("Vous n'avez pas le droit de transmettre une liste de candidats. Demandez à un administrateur de le faire.", ex.Message);
    }

    [Fact]
    public async Task MarquerCandidatsConvoquesAsync_sans_la_permission_est_refuse()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", []);

        var ex = await Assert.ThrowsAsync<DomainException>(() => Service.MarquerCandidatsConvoquesAsync(Guid.NewGuid(), Ct));

        Assert.Equal("Vous n'avez pas le droit de convoquer des candidats. Demandez à un administrateur de le faire.", ex.Message);
    }

    [Fact]
    public async Task EnregistrerResultatCandidatAsync_sans_la_permission_est_refuse()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", []);

        var ex = await Assert.ThrowsAsync<DomainException>(() =>
            Service.EnregistrerResultatCandidatAsync(Guid.NewGuid(), Guid.NewGuid(), ResultatExamenApi.Admis, Ct));

        Assert.Equal("Vous n'avez pas le droit d'enregistrer le résultat d'un candidat. Demandez à un administrateur de le faire.", ex.Message);
    }

    [Fact]
    public async Task AnnulerTransmissionAsync_sans_la_permission_est_refuse()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", []);

        var ex = await Assert.ThrowsAsync<DomainException>(() => Service.AnnulerTransmissionAsync(Guid.NewGuid(), Ct));

        Assert.Equal("Vous n'avez pas le droit d'annuler la transmission d'une liste de candidats. Demandez à un administrateur de le faire.", ex.Message);
    }

    [Fact]
    public async Task AnnulerConvocationAsync_sans_la_permission_est_refuse()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", []);

        var ex = await Assert.ThrowsAsync<DomainException>(() => Service.AnnulerConvocationAsync(Guid.NewGuid(), Ct));

        Assert.Equal("Vous n'avez pas le droit d'annuler la convocation des candidats. Demandez à un administrateur de le faire.", ex.Message);
    }

    [Fact]
    public async Task AjouterClasseAsync_sans_la_permission_est_refuse()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", []);

        var ex = await Assert.ThrowsAsync<DomainException>(() => Service.AjouterClasseAsync(Guid.NewGuid(), Guid.NewGuid(), Ct));

        Assert.Equal("Vous n'avez pas le droit d'ajouter une classe à une session d'examen. Demandez à un administrateur de le faire.", ex.Message);
    }

    [Fact]
    public async Task AjouterCandidatsDetectesAsync_sans_la_permission_est_refuse()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", []);

        var ex = await Assert.ThrowsAsync<DomainException>(() => Service.AjouterCandidatsDetectesAsync(Guid.NewGuid(), Ct));

        Assert.Equal("Vous n'avez pas le droit d'ajouter des candidats détectés automatiquement. Demandez à un administrateur de le faire.", ex.Message);
    }
}
