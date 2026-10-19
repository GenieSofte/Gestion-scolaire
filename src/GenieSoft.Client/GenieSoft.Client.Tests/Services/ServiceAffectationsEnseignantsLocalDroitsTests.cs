using System;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

[Collection("État applicatif statique séquentiel")]
public class ServiceAffectationsEnseignantsLocalDroitsTests : IDisposable
{
    public ServiceAffectationsEnseignantsLocalDroitsTests() => SessionUtilisateur.Fermer();

    public void Dispose() => SessionUtilisateur.Fermer();

    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;
    private static readonly ServiceAffectationsEnseignantsLocal Service = new();

    [Fact]
    public async Task CreerAffectationEnseignantAsync_sans_la_permission_est_refuse()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", []);

        var requete = new CreerAffectationEnseignantApiRequest(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), null, null, false);

        var ex = await Assert.ThrowsAsync<DomainException>(() => Service.CreerAffectationEnseignantAsync(requete, Ct));

        Assert.Equal("Vous n'avez pas le droit de créer une affectation d'enseignant. Demandez à un administrateur de le faire.", ex.Message);
    }
}
