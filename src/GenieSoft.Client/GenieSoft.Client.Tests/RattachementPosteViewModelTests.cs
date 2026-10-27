using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Auth;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Premier lancement d'un poste installé : rattachement à l'école par son code (2026-10-28).</summary>
public class RattachementPosteViewModelTests
{
    private sealed class FauxService : IServiceRattachementPoste
    {
        public EcoleRattachement? Ecole { get; set; }
        public string? Refus { get; set; }
        public int Appels { get; private set; }

        public Task<EcoleRattachement> TrouverEcoleAsync(string code, CancellationToken ct)
        {
            Appels++;
            return Refus is not null ? throw new RattachementEchoueException(Refus) : Task.FromResult(Ecole!);
        }
    }

    private static readonly EcoleRattachement Sahel = new(Guid.NewGuid(), "Complexe Scolaire Le Sahel", "Maradi");

    [Fact]
    public async Task Le_code_trouve_l_ecole_sans_rattacher_le_poste_avant_confirmation()
    {
        Guid? rattache = null;
        var vm = new RattachementPosteViewModel(new FauxService { Ecole = Sahel }, id => rattache = id) { Code = "k7pm-4xq2" };

        await vm.RechercherCommand.ExecuteAsync(null);

        Assert.True(vm.EstEcoleTrouvee);
        Assert.Equal("Complexe Scolaire Le Sahel — Maradi", vm.DescriptionEcole);
        Assert.Null(rattache);
    }

    [Fact]
    public async Task Confirmer_rattache_le_poste_puis_ouvre_la_connexion()
    {
        Guid? rattache = null;
        var vm = new RattachementPosteViewModel(new FauxService { Ecole = Sahel }, id => rattache = id) { Code = "K7PM4XQ2" };
        var ouvert = false;
        vm.PosteRattache += (_, _) => ouvert = true;
        await vm.RechercherCommand.ExecuteAsync(null);

        vm.ConfirmerCommand.Execute(null);

        Assert.Equal(Sahel.EtablissementId, rattache);
        Assert.True(ouvert);
    }

    [Fact]
    public async Task Un_code_mal_forme_est_signale_sans_appeler_le_serveur()
    {
        var service = new FauxService { Ecole = Sahel };
        var vm = new RattachementPosteViewModel(service, _ => { }) { Code = "K7PM" };

        await vm.RechercherCommand.ExecuteAsync(null);

        Assert.Equal(RattachementPosteViewModel.MessageCodeMalForme, vm.CodeErreur);
        Assert.Equal(0, service.Appels);
    }

    [Fact]
    public async Task Le_refus_du_serveur_est_affiche_tel_quel()
    {
        var vm = new RattachementPosteViewModel(new FauxService { Refus = ServiceRattachementPoste.MessageCodeInconnu }, _ => { }) { Code = "K7PM4XQ2" };

        await vm.RechercherCommand.ExecuteAsync(null);

        Assert.Equal(ServiceRattachementPoste.MessageCodeInconnu, vm.MessageErreur);
        Assert.False(vm.EstEcoleTrouvee);
    }

    [Fact]
    public async Task Retoucher_le_code_oublie_l_ecole_du_code_precedent()
    {
        Guid? rattache = null;
        var vm = new RattachementPosteViewModel(new FauxService { Ecole = Sahel }, id => rattache = id) { Code = "K7PM4XQ2" };
        await vm.RechercherCommand.ExecuteAsync(null);

        vm.Code = "K7PM4XQ3";
        vm.ConfirmerCommand.Execute(null);

        Assert.False(vm.EstEcoleTrouvee);
        Assert.Null(rattache);
    }

    [Fact]
    public async Task Un_dossier_de_donnees_inaccessible_ne_ferme_pas_l_ecran()
    {
        var vm = new RattachementPosteViewModel(new FauxService { Ecole = Sahel }, _ => throw new UnauthorizedAccessException()) { Code = "K7PM4XQ2" };
        var ouvert = false;
        vm.PosteRattache += (_, _) => ouvert = true;
        await vm.RechercherCommand.ExecuteAsync(null);

        vm.ConfirmerCommand.Execute(null);

        Assert.False(ouvert);
        Assert.NotNull(vm.MessageErreur);
    }
}
