using GenieSoft.Client.Data;
using GenieSoft.Client.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

/// <summary>
/// Couvre ServiceStatutsElevesLocal — aucun test n'existait avant cette
/// revue (2026-10-02, RAPPORT.md §39.19). Corrige au passage un second bug
/// réel du même type que §39.18 : CompteCommeActif était silencieusement
/// perdu ici aussi (jamais remonté par ObtenirStatutsElevesAsync), alors que
/// l'entité Domain StatutEleve le porte bien — ArchiverAsync/ReactiverAsync
/// n'auraient jamais pu s'appuyer sur ce champ en fonctionnement hors ligne
/// (local-first), seulement en passant par l'Api.
/// </summary>
[Collection("État applicatif statique séquentiel")]
public class ServiceStatutsElevesLocalTests
{
    [Fact]
    public async Task CreerStatutEleveAsync_est_ensuite_relu_avec_son_vrai_CompteCommeActif()
    {
        var etablissementId = Guid.NewGuid();
        ConfigurationClientDeTest.DefinirEtablissement(etablissementId);

        var service = new ServiceStatutsElevesLocal();
        var requete = new CreerStatutEleveApiRequest("TRANSFERE", "Transféré", CompteCommeActif: false);

        var id = await service.CreerStatutEleveAsync(requete, TestContext.Current.CancellationToken);
        var statuts = await service.ObtenirStatutsElevesAsync(TestContext.Current.CancellationToken);

        var statut = Assert.Single(statuts, s => s.Id == id);
        Assert.Equal("TRANSFERE", statut.Code);
        Assert.Equal("Transféré", statut.Libelle);
        Assert.False(statut.Systeme);
        Assert.False(statut.CompteCommeActif);
    }

    [Fact]
    public async Task CreerStatutEleveAsync_refuse_un_code_deja_utilise_par_le_meme_etablissement()
    {
        var etablissementId = Guid.NewGuid();
        ConfigurationClientDeTest.DefinirEtablissement(etablissementId);

        var service = new ServiceStatutsElevesLocal();
        await service.CreerStatutEleveAsync(new CreerStatutEleveApiRequest("ADMIS", "Admis"), TestContext.Current.CancellationToken);

        await Assert.ThrowsAsync<DbUpdateException>(() =>
            service.CreerStatutEleveAsync(new CreerStatutEleveApiRequest("ADMIS", "Admis (doublon)"), TestContext.Current.CancellationToken));
    }
}
