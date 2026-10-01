using GenieSoft.Client.Services;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

/// <summary>Corrige un vrai plantage signalé par l'utilisateur (2026-10-01) :
/// assigner deux fois le même coefficient (matière + niveau + année) à
/// l'écran Fiche matière faisait planter l'app au lieu d'afficher un
/// message. La contrainte unique existe déjà sur les DEUX bases
/// (CoefficientMatiereConfiguration, partagée serveur/local), mais rien ne
/// traduisait la DbUpdateException/SqliteException brute qui en résultait
/// en message humain — d'où cette vérification proactive avant écriture,
/// même patron que ServiceGrillesTarifairesLocal.CreerGrilleTarifaireAsync.</summary>
[Collection("État applicatif statique séquentiel")]
public class ServiceCoefficientsMatiereLocalTests
{
    [Fact]
    public async Task CreerCoefficientAsync_cree_reellement_un_coefficient()
    {
        var etablissementId = Guid.NewGuid();
        ConfigurationClientDeTest.DefinirEtablissement(etablissementId);

        var service = new ServiceCoefficientsMatiereLocal();
        var requete = new CreerCoefficientMatiereApiRequest(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 4m);

        var id = await service.CreerCoefficientAsync(requete, TestContext.Current.CancellationToken);

        var coefficients = await service.ObtenirCoefficientsAsync(TestContext.Current.CancellationToken);
        var cree = Assert.Single(coefficients, c => c.Id == id);
        Assert.Equal(requete.MatiereId, cree.MatiereId);
        Assert.Equal(requete.NiveauClasseId, cree.NiveauClasseId);
        Assert.Equal(requete.AnneeScolaireId, cree.AnneeScolaireId);
        Assert.Equal(4m, cree.Coefficient);
    }

    [Fact]
    public async Task CreerCoefficientAsync_refuse_un_doublon_matiere_niveau_annee_avec_un_message_clair()
    {
        var etablissementId = Guid.NewGuid();
        ConfigurationClientDeTest.DefinirEtablissement(etablissementId);

        var service = new ServiceCoefficientsMatiereLocal();
        var matiereId = Guid.NewGuid();
        var niveauClasseId = Guid.NewGuid();
        var anneeScolaireId = Guid.NewGuid();

        await service.CreerCoefficientAsync(
            new CreerCoefficientMatiereApiRequest(matiereId, niveauClasseId, anneeScolaireId, 4m),
            TestContext.Current.CancellationToken);

        var exception = await Assert.ThrowsAsync<DomainException>(() => service.CreerCoefficientAsync(
            new CreerCoefficientMatiereApiRequest(matiereId, niveauClasseId, anneeScolaireId, 3m),
            TestContext.Current.CancellationToken));

        Assert.Equal("Un coefficient existe déjà pour cette matière, ce niveau et cette année scolaire.", exception.Message);

        // Le doublon refusé n'a pas été écrit : une seule ligne doit exister.
        var coefficients = await service.ObtenirCoefficientsAsync(TestContext.Current.CancellationToken);
        Assert.Single(coefficients, c => c.MatiereId == matiereId && c.NiveauClasseId == niveauClasseId && c.AnneeScolaireId == anneeScolaireId);
    }

    [Fact]
    public async Task CreerCoefficientAsync_accepte_le_meme_niveau_pour_une_autre_annee_scolaire()
    {
        var etablissementId = Guid.NewGuid();
        ConfigurationClientDeTest.DefinirEtablissement(etablissementId);

        var service = new ServiceCoefficientsMatiereLocal();
        var matiereId = Guid.NewGuid();
        var niveauClasseId = Guid.NewGuid();

        await service.CreerCoefficientAsync(
            new CreerCoefficientMatiereApiRequest(matiereId, niveauClasseId, Guid.NewGuid(), 4m),
            TestContext.Current.CancellationToken);

        // Même matière/niveau, mais une année scolaire DIFFÉRENTE : pas un
        // doublon, doit réussir (le triplet complet matière+niveau+année
        // doit différer, pas seulement une partie).
        var id = await service.CreerCoefficientAsync(
            new CreerCoefficientMatiereApiRequest(matiereId, niveauClasseId, Guid.NewGuid(), 5m),
            TestContext.Current.CancellationToken);

        var coefficients = await service.ObtenirCoefficientsAsync(TestContext.Current.CancellationToken);
        Assert.Contains(coefficients, c => c.Id == id);
        Assert.Equal(2, coefficients.Count(c => c.MatiereId == matiereId && c.NiveauClasseId == niveauClasseId));
    }
}
