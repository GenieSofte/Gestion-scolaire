using GenieSoft.Client.Data;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

[Collection("État applicatif statique séquentiel")]
public class ServiceGrillesTarifairesLocalTests
{
    [Fact]
    public async Task ObtenirGrillesTarifairesAsync_renvoie_point_interrogation_quand_la_reference_est_absente_du_cache_local()
    {
        var etablissementId = Guid.NewGuid();
        ConfigurationClientDeTest.DefinirEtablissement(etablissementId);

        Guid grilleId;
        await using (var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut())
        {
            // TypeFraisId et PeriodeFraisId ne correspondent à aucun TypeFrais/PeriodeFrais
            // présent localement (cache partiel, comme après une synchronisation incomplète).
            var grille = new GrilleTarifaire(
                etablissementId, Guid.NewGuid(), Guid.NewGuid(), Secteur.Public, TypeEnseignement.General, 5000m);
            grilleId = grille.Id;

            new LocalGrilleTarifaireRepository(contexte).Ajouter(grille);
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        var service = new ServiceGrillesTarifairesLocal();
        var resultat = await service.ObtenirGrillesTarifairesAsync(TestContext.Current.CancellationToken);

        var dto = Assert.Single(resultat, g => g.Id == grilleId);
        Assert.Equal("?", dto.TypeFraisNom);
        Assert.Equal("?", dto.PeriodeFraisLibelle);
    }
}
