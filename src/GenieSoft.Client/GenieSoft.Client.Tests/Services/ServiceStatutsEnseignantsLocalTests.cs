using GenieSoft.Client.Data;
using GenieSoft.Client.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

/// <summary>Couvre ServiceStatutsEnseignantsLocal.CreerStatutEnseignantAsync —
/// aucun test n'existait avant cette revue (2026-10-04, "Statuts des
/// enseignants" dans Paramètres > Académique).</summary>
[Collection("État applicatif statique séquentiel")]
public class ServiceStatutsEnseignantsLocalTests
{
    [Fact]
    public async Task CreerStatutEnseignantAsync_est_ensuite_relu()
    {
        var etablissementId = Guid.NewGuid();
        ConfigurationClientDeTest.DefinirEtablissement(etablissementId);

        var service = new ServiceStatutsEnseignantsLocal();
        var requete = new CreerStatutEnseignantApiRequest("VACATAIRE", "Vacataire");

        var id = await service.CreerStatutEnseignantAsync(requete, TestContext.Current.CancellationToken);
        var statuts = await service.ObtenirStatutsEnseignantsAsync(TestContext.Current.CancellationToken);

        var statut = Assert.Single(statuts, s => s.Id == id);
        Assert.Equal("VACATAIRE", statut.Code);
        Assert.Equal("Vacataire", statut.Libelle);
        Assert.False(statut.Systeme);
    }

    [Fact]
    public async Task CreerStatutEnseignantAsync_refuse_un_code_deja_utilise_par_le_meme_etablissement()
    {
        var etablissementId = Guid.NewGuid();
        ConfigurationClientDeTest.DefinirEtablissement(etablissementId);

        var service = new ServiceStatutsEnseignantsLocal();
        await service.CreerStatutEnseignantAsync(new CreerStatutEnseignantApiRequest("PERMANENT", "Permanent"), TestContext.Current.CancellationToken);

        await Assert.ThrowsAsync<DbUpdateException>(() =>
            service.CreerStatutEnseignantAsync(new CreerStatutEnseignantApiRequest("PERMANENT", "Permanent (doublon)"), TestContext.Current.CancellationToken));
    }
}
