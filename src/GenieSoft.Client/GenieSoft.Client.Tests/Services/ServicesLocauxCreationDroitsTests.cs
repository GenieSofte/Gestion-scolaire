using System;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

/// <summary>
/// Synchronisation fermée par défaut (plan du 2026-10-28, tâche 4) : ces écritures n'avaient aucune garde sur le poste, seulement le
/// masquage de l'écran. Le serveur les refuse désormais sans le droit ; sans garde locale, l'utilisateur verrait son action acceptée
/// puis rejetée en anomalie de synchronisation, au lieu d'un refus clair au moment d'agir.
/// </summary>
[Collection("État applicatif statique séquentiel")]
public class ServicesLocauxCreationDroitsTests : IDisposable
{
    public ServicesLocauxCreationDroitsTests()
    {
        SessionUtilisateur.Fermer();
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", []);
    }

    public void Dispose() => SessionUtilisateur.Fermer();

    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;

    private static async Task RefuseAsync(Func<Task> action, string actionAttendue)
    {
        var ex = await Assert.ThrowsAsync<DomainException>(action);
        Assert.Equal($"Vous n'avez pas le droit {actionAttendue}. Demandez à un administrateur de le faire.", ex.Message);
    }

    [Fact]
    public Task CreerEleveAsync_sans_la_permission_est_refuse() => RefuseAsync(
        () => new ServiceElevesLocal().CreerEleveAsync(
            new CreerEleveApiRequest("NE-0001", "Aminata", "Souleymane", new DateTime(2012, 3, 15), Guid.NewGuid(), "F"), Ct),
        "d'enregistrer un élève");

    [Fact]
    public Task CreerEnseignantAsync_sans_la_permission_est_refuse() => RefuseAsync(
        () => new ServiceEnseignantsLocal().CreerEnseignantAsync(
            new CreerEnseignantApiRequest("Moussa", "Traoré", Guid.NewGuid(), null, "M", null, null, null, null, null), Ct),
        "d'enregistrer un enseignant");

    [Fact]
    public Task CreerPresenceAsync_sans_la_permission_est_refuse() => RefuseAsync(
        () => new ServicePresencesLocal().CreerPresenceAsync(
            new CreerPresenceApiRequest(Guid.NewGuid(), Guid.NewGuid(), DateTime.Today, StatutPresenceApi.Absent, null), Ct),
        "de faire l'appel");

    [Fact]
    public Task ModifierPresenceAsync_sans_la_permission_est_refuse() => RefuseAsync(
        () => new ServicePresencesLocal().ModifierPresenceAsync(Guid.NewGuid(), new ModifierPresenceApiRequest(StatutPresenceApi.Present, null), Ct),
        "de modifier une présence");

    [Fact]
    public Task CreerPaiementAsync_sans_la_permission_est_refuse() => RefuseAsync(
        () => new ServicePaiementsLocal().CreerPaiementAsync(
            new CreerPaiementApiRequest(Guid.NewGuid(), Guid.NewGuid(), 15000m, DateTime.Today, Guid.NewGuid(), null, "R-0001", null), Ct),
        "d'enregistrer un paiement");

    [Fact]
    public Task CreerPaiementsAsync_sans_la_permission_est_refuse() => RefuseAsync(
        () => new ServicePaiementsLocal().CreerPaiementsAsync(
            new CreerPaiementsApiRequest(Guid.NewGuid(), Guid.NewGuid(), DateTime.Today, []), Ct),
        "d'enregistrer un paiement");
}
