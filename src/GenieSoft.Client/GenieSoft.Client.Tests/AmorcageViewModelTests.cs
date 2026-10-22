using System;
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
/// </summary>
public class AmorcageViewModelTests
{
    private sealed class FakeAmorcageRepository : IAmorcageRepository
    {
        public AmorcerEtablissementApiRequest? DerniereRequete { get; private set; }
        public string? DerniereCle { get; private set; }
        public Exception? Echec { get; set; }
        public Guid EtablissementIdRetourne { get; set; } = Guid.NewGuid();

        public Task<AmorcerEtablissementApiResult> AmorcerEtablissementAsync(string cleAmorcage, AmorcerEtablissementApiRequest requete, CancellationToken ct)
        {
            DerniereCle = cleAmorcage;
            DerniereRequete = requete;
            if (Echec is not null) throw Echec;
            return Task.FromResult(new AmorcerEtablissementApiResult(EtablissementIdRetourne, Guid.NewGuid()));
        }
    }

    private static AmorcageViewModel CreerViewModelValide(FakeAmorcageRepository repo)
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        var vm = new AmorcageViewModel(repo)
        {
            CleAmorcage = "cle-secrete-test",
            NomEtablissement = "Complexe Scolaire Le Sahel",
            NomCompletAdmin = "Amadou Souley",
            NomUtilisateurAdmin = "amadou.souley",
            MotDePasseAdmin = "MotDePasseSolide123!",
            ConfirmationMotDePasseAdmin = "MotDePasseSolide123!",
        };
        return vm;
    }

    [Fact]
    public async Task Amorcer_refuse_si_des_champs_obligatoires_sont_vides()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        var repo = new FakeAmorcageRepository();
        var vm = new AmorcageViewModel(repo);

        await vm.AmorcerCommand.ExecuteAsync(null);

        Assert.Equal("Saisissez la clé d'amorçage.", vm.CleAmorcageErreur);
        Assert.Equal("Saisissez le nom de l'établissement.", vm.NomEtablissementErreur);
        Assert.Null(repo.DerniereRequete);
    }

    [Fact]
    public async Task Amorcer_refuse_un_mot_de_passe_trop_court()
    {
        var repo = new FakeAmorcageRepository();
        var vm = CreerViewModelValide(repo);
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
        var vm = CreerViewModelValide(repo);
        vm.ConfirmationMotDePasseAdmin = "AutreMotDePasse123!";

        await vm.AmorcerCommand.ExecuteAsync(null);

        Assert.Equal("Les mots de passe ne correspondent pas.", vm.ConfirmationMotDePasseAdminErreur);
        Assert.Null(repo.DerniereRequete);
    }

    [Fact]
    public async Task Amorcer_reussit_transmet_le_secteur_choisi_et_affiche_un_message_de_succes()
    {
        var repo = new FakeAmorcageRepository();
        var vm = CreerViewModelValide(repo);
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
        var vm = CreerViewModelValide(repo);

        await vm.AmorcerCommand.ExecuteAsync(null);

        Assert.True(vm.ErreurVisible);
        Assert.Equal("Clé d'amorçage incorrecte.", vm.ErreurMessage);
        Assert.Null(vm.MessageSucces);
    }
}
