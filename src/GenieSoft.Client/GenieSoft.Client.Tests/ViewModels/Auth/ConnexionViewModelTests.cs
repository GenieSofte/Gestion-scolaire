using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Auth;
using Xunit;

namespace GenieSoft.Client.Tests.ViewModels.Auth;

public class ConnexionViewModelTests
{
    /// <summary>Double de test minimal d'IServiceAuthentification — succès ou
    /// échec configurable, sans jamais faire de vrai appel réseau.</summary>
    private sealed class ServiceAuthentificationDeTest : IServiceAuthentification
    {
        private readonly Exception? _exceptionALever;
        public int NombreAppels { get; private set; }

        public ServiceAuthentificationDeTest(Exception? exceptionALever = null) => _exceptionALever = exceptionALever;

        public Task SeConnecterAsync(string nomUtilisateur, string motDePasse, CancellationToken ct)
        {
            NombreAppels++;
            return _exceptionALever is not null ? Task.FromException(_exceptionALever) : Task.CompletedTask;
        }
    }

    private static ConnexionViewModel CreerViewModel(IServiceAuthentification enLigne, IServiceAuthentification repliLocal)
    {
        var vm = new ConnexionViewModel(enLigne, repliLocal);
        vm.Identifiant = "test.local";
        vm.MotDePasse = "MotDePasseSolide123!";
        return vm;
    }

    [Fact]
    public async Task SeConnecter_reussit_en_ligne_sans_tenter_le_repli_local()
    {
        var enLigne = new ServiceAuthentificationDeTest();
        var repliLocal = new ServiceAuthentificationDeTest();
        var vm = CreerViewModel(enLigne, repliLocal);
        var connexionReussieLevee = false;
        vm.ConnexionReussie += (_, _) => connexionReussieLevee = true;

        await vm.SeConnecterCommand.ExecuteAsync(null);

        Assert.True(connexionReussieLevee);
        Assert.Equal(1, enLigne.NombreAppels);
        Assert.Equal(0, repliLocal.NombreAppels);
        Assert.False(vm.ErreurVisible);
    }

    [Fact]
    public async Task SeConnecter_rejet_explicite_n_essaie_pas_le_repli_local()
    {
        var enLigne = new ServiceAuthentificationDeTest(new ConnexionEchoueeException("Identifiants invalides."));
        var repliLocal = new ServiceAuthentificationDeTest();
        var vm = CreerViewModel(enLigne, repliLocal);

        await vm.SeConnecterCommand.ExecuteAsync(null);

        Assert.Equal(0, repliLocal.NombreAppels);
        Assert.True(vm.ErreurVisible);
        Assert.Equal("Identifiants invalides.", vm.ErreurMessage);
    }

    [Fact]
    public async Task SeConnecter_indisponibilite_reseau_tente_le_repli_local_et_reussit()
    {
        var enLigne = new ServiceAuthentificationDeTest(new ConnexionReseauIndisponibleException("Impossible de joindre le serveur."));
        var repliLocal = new ServiceAuthentificationDeTest();
        var vm = CreerViewModel(enLigne, repliLocal);
        var connexionReussieLevee = false;
        vm.ConnexionReussie += (_, _) => connexionReussieLevee = true;

        await vm.SeConnecterCommand.ExecuteAsync(null);

        Assert.Equal(1, repliLocal.NombreAppels);
        Assert.True(connexionReussieLevee);
        Assert.False(vm.ErreurVisible);
    }

    [Fact]
    public async Task SeConnecter_indisponibilite_reseau_puis_echec_du_repli_local_affiche_une_erreur()
    {
        var enLigne = new ServiceAuthentificationDeTest(new ConnexionReseauIndisponibleException("Impossible de joindre le serveur."));
        var repliLocal = new ServiceAuthentificationDeTest(new ConnexionEchoueeException("Identifiants invalides."));
        var vm = CreerViewModel(enLigne, repliLocal);

        await vm.SeConnecterCommand.ExecuteAsync(null);

        Assert.Equal(1, repliLocal.NombreAppels);
        Assert.True(vm.ErreurVisible);
        Assert.Equal("Identifiants invalides.", vm.ErreurMessage);
    }
}
