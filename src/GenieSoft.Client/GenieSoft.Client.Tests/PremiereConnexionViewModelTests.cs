using System;
using Avalonia.Headless.XUnit;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Auth;
using Xunit;

namespace GenieSoft.Client.Tests;

[Collection("État applicatif statique séquentiel")]
public class PremiereConnexionViewModelTests
{
    private sealed class FakeUtilisateurRepository : IUtilisateurRepository
    {
        public ChangerMotDePasseApiRequest? DerniereDemande { get; private set; }
        public Exception? Echec { get; set; }

        public Task<IReadOnlyList<UtilisateurApiDto>> ObtenirUtilisateursAsync(CancellationToken ct) => throw new NotSupportedException();
        public Task<CreerUtilisateurResultat> CreerUtilisateurAsync(CreerUtilisateurApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task<string> ReinitialiserMotDePasseAsync(Guid utilisateurId, CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerStatutActifAsync(Guid utilisateurId, bool actif, CancellationToken ct) => throw new NotSupportedException();
        public Task AssignerRoleAsync(Guid utilisateurId, Guid roleId, CancellationToken ct) => throw new NotSupportedException();

        public Task ChangerMonMotDePasseAsync(ChangerMotDePasseApiRequest requete, CancellationToken ct)
        {
            DerniereDemande = requete;
            if (Echec is not null) throw Echec;
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task DefinirMotDePasseAsync_appelle_le_service_avec_lancien_mot_de_passe_du_contexte_et_leve_MotDePasseDefini()
    {
        try
        {
            ContextePremiereConnexion.MotDePasseActuel = "TempPass123!";
            var fake = new FakeUtilisateurRepository();
            var vm = new PremiereConnexionViewModel(fake) { NouveauMotDePasse = "NouveauMotDePasseSolide1!", ConfirmerMotDePasse = "NouveauMotDePasseSolide1!" };
            var leve = false;
            vm.MotDePasseDefini += (_, _) => leve = true;

            await vm.DefinirMotDePasseCommand.ExecuteAsync(null);

            Assert.Null(ContextePremiereConnexion.MotDePasseActuel);
            Assert.Equal("TempPass123!", fake.DerniereDemande?.MotDePasseActuel);
            Assert.Equal("NouveauMotDePasseSolide1!", fake.DerniereDemande?.NouveauMotDePasse);
            Assert.True(leve);
        }
        finally
        {
            ContextePremiereConnexion.MotDePasseActuel = null;
        }
    }

    [Fact]
    public async Task DefinirMotDePasseAsync_affiche_lerreur_serveur_et_ne_leve_pas_MotDePasseDefini_en_cas_dechec()
    {
        try
        {
            ContextePremiereConnexion.MotDePasseActuel = "TempPass123!";
            var fake = new FakeUtilisateurRepository { Echec = new AppelApiEchoueException("Mot de passe actuel incorrect.") };
            var vm = new PremiereConnexionViewModel(fake) { NouveauMotDePasse = "NouveauMotDePasseSolide1!", ConfirmerMotDePasse = "NouveauMotDePasseSolide1!" };
            var leve = false;
            vm.MotDePasseDefini += (_, _) => leve = true;

            await vm.DefinirMotDePasseCommand.ExecuteAsync(null);

            Assert.Equal("Mot de passe actuel incorrect.", vm.ErreurServeur);
            Assert.False(leve);
        }
        finally
        {
            ContextePremiereConnexion.MotDePasseActuel = null;
        }
    }

    [Fact]
    public async Task DefinirMotDePasseAsync_ne_change_rien_si_les_mots_de_passe_ne_correspondent_pas()
    {
        var fake = new FakeUtilisateurRepository();
        var vm = new PremiereConnexionViewModel(fake) { NouveauMotDePasse = "AAA", ConfirmerMotDePasse = "BBB" };

        await vm.DefinirMotDePasseCommand.ExecuteAsync(null);

        Assert.Null(fake.DerniereDemande);
        Assert.Equal("Les mots de passe ne correspondent pas.", vm.ConfirmerMotDePasseErreur);
    }

    [AvaloniaFact]
    public void ConstructeurParameterless_resout_via_le_conteneur_sans_exception()
    {
        var vm = new PremiereConnexionViewModel();

        Assert.NotNull(vm);
    }
}
