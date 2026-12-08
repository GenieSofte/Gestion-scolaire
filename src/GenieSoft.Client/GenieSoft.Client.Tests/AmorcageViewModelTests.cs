using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.Tests.Services;
using GenieSoft.Client.ViewModels.Auth;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Couvre AmorcageViewModel (2026-09-20, recommandation UX/UI validée) :
/// outil de provisionnement interne GénieSchool, pas une auto-inscription
/// publique. Un succès n'ouvre PAS de session : il réécrit
/// "client.settings.json" (poste configuré pour un seul établissement fixe,
/// voir ConfigurationClient) et affiche un message invitant à redémarrer.
/// Le pays vient du référentiel (RAPPORT.md §127.10), plus d'un code écrit en dur.
/// </summary>
public class AmorcageViewModelTests
{
    // Jamais le vrai dossier du poste : une réussite y écrirait une école inventée dans « poste.json ».
    private static readonly string Dossier = Directory.CreateTempSubdirectory("amorcage-tests-").FullName;

    private static readonly PaysAmorcageApiDto Niger = new("NE", "Niger");
    private static readonly PaysAmorcageApiDto Mali = new("ML", "Mali");

    private sealed class FakeAmorcageRepository : IAmorcageRepository
    {
        public AmorcerEtablissementApiRequest? DerniereRequete { get; private set; }
        public string? DerniereCle { get; private set; }
        public Exception? Echec { get; set; }
        public Guid EtablissementIdRetourne { get; set; } = Guid.NewGuid();
        public IReadOnlyList<PaysAmorcageApiDto> PaysRetournes { get; set; } = [Niger, Mali];
        public Exception? EchecPays { get; set; }
        public int AppelsPays { get; private set; }

        public Task<AmorcerEtablissementApiResult> AmorcerEtablissementAsync(string cleAmorcage, AmorcerEtablissementApiRequest requete, CancellationToken ct)
        {
            DerniereCle = cleAmorcage;
            DerniereRequete = requete;
            if (Echec is not null) throw Echec;
            return Task.FromResult(new AmorcerEtablissementApiResult(EtablissementIdRetourne, Guid.NewGuid()));
        }

        public Task<IReadOnlyList<PaysAmorcageApiDto>> ObtenirPaysAsync(string cleAmorcage, CancellationToken ct)
        {
            AppelsPays++;
            DerniereCle = cleAmorcage;
            if (EchecPays is not null) throw EchecPays;
            return Task.FromResult(PaysRetournes);
        }
    }

    private static async Task<AmorcageViewModel> CreerViewModelValideAsync(FakeAmorcageRepository repo)
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        var vm = new AmorcageViewModel(repo, Dossier)
        {
            CleAmorcage = "cle-secrete-test",
            NomEtablissement = "Complexe Scolaire Le Sahel",
            NomCompletAdmin = "Amadou Souley",
            NomUtilisateurAdmin = "amadou.souley",
            MotDePasseAdmin = "MotDePasseSolide123!",
            ConfirmationMotDePasseAdmin = "MotDePasseSolide123!",
        };
        await vm.ChargerPaysCommand.ExecuteAsync(null);
        vm.PaysSelectionne = Niger;
        return vm;
    }

    [Fact]
    public async Task Amorcer_refuse_si_des_champs_obligatoires_sont_vides()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        var repo = new FakeAmorcageRepository();
        var vm = new AmorcageViewModel(repo, Dossier);

        await vm.AmorcerCommand.ExecuteAsync(null);

        Assert.Equal("Saisissez la clé d'amorçage.", vm.CleAmorcageErreur);
        Assert.Equal("Saisissez le nom de l'établissement.", vm.NomEtablissementErreur);
        Assert.Equal("Chargez la liste des pays avec la clé d'amorçage, puis choisissez le pays de l'établissement.", vm.PaysErreur);
        Assert.Null(repo.DerniereRequete);
    }

    [Fact]
    public async Task Amorcer_refuse_un_mot_de_passe_trop_court()
    {
        var repo = new FakeAmorcageRepository();
        var vm = await CreerViewModelValideAsync(repo);
        vm.MotDePasseAdmin = "court";
        vm.ConfirmationMotDePasseAdmin = "court";

        await vm.AmorcerCommand.ExecuteAsync(null);

        Assert.Equal("Le mot de passe doit contenir au moins 12 caractères (il en a 5).", vm.MotDePasseAdminErreur);
        Assert.Null(repo.DerniereRequete);
    }

    [Fact]
    public async Task Amorcer_refuse_une_confirmation_qui_ne_correspond_pas()
    {
        var repo = new FakeAmorcageRepository();
        var vm = await CreerViewModelValideAsync(repo);
        vm.ConfirmationMotDePasseAdmin = "AutreMotDePasse123!";

        await vm.AmorcerCommand.ExecuteAsync(null);

        Assert.Equal("Les mots de passe ne correspondent pas.", vm.ConfirmationMotDePasseAdminErreur);
        Assert.Null(repo.DerniereRequete);
    }

    [Fact]
    public async Task Amorcer_reussit_transmet_le_secteur_choisi_et_affiche_un_message_de_succes()
    {
        var repo = new FakeAmorcageRepository();
        var vm = await CreerViewModelValideAsync(repo);
        vm.DefinirSecteurPriveCommand.Execute(null);

        await vm.AmorcerCommand.ExecuteAsync(null);

        Assert.NotNull(repo.DerniereRequete);
        Assert.Equal("cle-secrete-test", repo.DerniereCle);
        Assert.Equal(SecteurApi.Prive, repo.DerniereRequete!.Secteur);
        Assert.Equal("Complexe Scolaire Le Sahel", repo.DerniereRequete.NomEtablissement);
        Assert.Contains("créé", vm.MessageSucces);
        Assert.False(vm.ErreurVisible);
    }

    [Fact]
    public async Task Amorcer_affiche_lerreur_du_serveur_en_cas_dechec()
    {
        var repo = new FakeAmorcageRepository { Echec = new AmorcageEchoueException("Clé d'amorçage incorrecte.") };
        var vm = await CreerViewModelValideAsync(repo);

        await vm.AmorcerCommand.ExecuteAsync(null);

        Assert.True(vm.ErreurVisible);
        Assert.Equal("Clé d'amorçage incorrecte.", vm.ErreurMessage);
        Assert.Null(vm.MessageSucces);
    }

    [Fact]
    public async Task Amorcer_transmet_le_code_du_pays_choisi_dans_le_referentiel()
    {
        var repo = new FakeAmorcageRepository();
        var vm = await CreerViewModelValideAsync(repo);
        vm.PaysSelectionne = Mali;

        await vm.AmorcerCommand.ExecuteAsync(null);

        Assert.Equal("ML", repo.DerniereRequete!.CodePays);
        Assert.Contains("Mali", vm.MessageSucces);
    }

    [Fact]
    public async Task Amorcer_refuse_tant_qu_aucun_pays_n_est_choisi_dans_la_liste_chargee()
    {
        var repo = new FakeAmorcageRepository();
        var vm = await CreerViewModelValideAsync(repo);
        vm.PaysSelectionne = null;

        await vm.AmorcerCommand.ExecuteAsync(null);

        Assert.Equal("Choisissez le pays de l'établissement dans la liste.", vm.PaysErreur);
        Assert.Null(repo.DerniereRequete);
    }

    [Fact]
    public async Task ChargerPays_exige_la_cle_d_amorcage_sans_appeler_le_serveur()
    {
        var repo = new FakeAmorcageRepository();
        var vm = new AmorcageViewModel(repo, Dossier);

        await vm.ChargerPaysCommand.ExecuteAsync(null);

        Assert.Equal("Saisissez la clé d'amorçage pour afficher la liste des pays.", vm.CleAmorcageErreur);
        Assert.Equal(0, repo.AppelsPays);
        Assert.Empty(vm.Pays);
    }

    [Fact]
    public async Task ChargerPays_propose_la_liste_sans_choisir_a_la_place_de_l_operateur()
    {
        var repo = new FakeAmorcageRepository();
        var vm = new AmorcageViewModel(repo, Dossier) { CleAmorcage = "cle-secrete-test" };

        await vm.ChargerPaysCommand.ExecuteAsync(null);

        Assert.Equal([Niger, Mali], vm.Pays);
        Assert.Null(vm.PaysSelectionne);
        Assert.Null(vm.PaysErreur);
        Assert.Equal("2 pays disponibles : choisissez celui de l'établissement.", vm.PaysAide);
        Assert.False(vm.ChargementPays);
    }

    [Fact]
    public async Task ChargerPays_choisit_d_office_le_seul_pays_du_referentiel()
    {
        var repo = new FakeAmorcageRepository { PaysRetournes = [Niger] };
        var vm = new AmorcageViewModel(repo, Dossier) { CleAmorcage = "cle-secrete-test" };

        await vm.ChargerPaysCommand.ExecuteAsync(null);

        Assert.Equal(Niger, vm.PaysSelectionne);
        Assert.Equal("Un seul pays dans le référentiel : il est choisi d'office.", vm.PaysAide);
    }

    [Fact]
    public async Task ChargerPays_garde_le_pays_deja_choisi_quand_on_recharge_la_liste()
    {
        var repo = new FakeAmorcageRepository();
        var vm = new AmorcageViewModel(repo, Dossier) { CleAmorcage = "cle-secrete-test" };
        await vm.ChargerPaysCommand.ExecuteAsync(null);
        vm.PaysSelectionne = Mali;
        repo.PaysRetournes = [Niger, new PaysAmorcageApiDto("ML", "Mali"), new PaysAmorcageApiDto("BF", "Burkina Faso")];

        await vm.ChargerPaysCommand.ExecuteAsync(null);

        Assert.Equal("ML", vm.PaysSelectionne?.Code);
    }

    [Fact]
    public async Task ChargerPays_signale_un_referentiel_vide()
    {
        var repo = new FakeAmorcageRepository { PaysRetournes = [] };
        var vm = new AmorcageViewModel(repo, Dossier) { CleAmorcage = "cle-secrete-test" };

        await vm.ChargerPaysCommand.ExecuteAsync(null);

        Assert.Equal(
            "Aucun pays n'est encore enregistré dans le référentiel : ajoutez-le depuis le tableau de bord GénieSchool, puis rechargez la liste.",
            vm.PaysErreur);
        Assert.Null(vm.PaysAide);
    }

    [Fact]
    public async Task ChargerPays_affiche_le_message_clair_du_service_en_cas_d_echec()
    {
        var repo = new FakeAmorcageRepository
        {
            EchecPays = new AmorcageEchoueException("Clé d'amorçage incorrecte : la liste des pays ne peut pas être affichée."),
        };
        var vm = new AmorcageViewModel(repo, Dossier) { CleAmorcage = "mauvaise-cle" };

        await vm.ChargerPaysCommand.ExecuteAsync(null);

        Assert.Equal("Clé d'amorçage incorrecte : la liste des pays ne peut pas être affichée.", vm.PaysErreur);
        Assert.Empty(vm.Pays);
        Assert.False(vm.ChargementPays);
    }

    [Fact]
    public async Task Choisir_un_pays_efface_l_erreur_du_champ()
    {
        var repo = new FakeAmorcageRepository();
        var vm = await CreerViewModelValideAsync(repo);
        vm.PaysSelectionne = null;
        await vm.AmorcerCommand.ExecuteAsync(null);

        vm.PaysSelectionne = Niger;

        Assert.Null(vm.PaysErreur);
    }
}
