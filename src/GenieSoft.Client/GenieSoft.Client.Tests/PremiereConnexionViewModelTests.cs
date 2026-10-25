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
        public Task<string> ReinitialiserMotDePasseAsync(Guid utilisateurId, string motDePasseAdministrateur, CancellationToken ct) => throw new NotSupportedException();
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
        var vm = new PremiereConnexionViewModel(fake) { NouveauMotDePasse = "NouveauMotDePasseSolide1!", ConfirmerMotDePasse = "NouveauMotDePasseSolide2!" };

        await vm.DefinirMotDePasseCommand.ExecuteAsync(null);

        Assert.Null(fake.DerniereDemande);
        Assert.Null(vm.NouveauMotDePasseErreur);
        Assert.Equal("Les deux mots de passe ne correspondent pas.", vm.ConfirmerMotDePasseErreur);
    }

    // RAPPORT.md §102, lot 1A : la règle des 12 caractères n'était appliquée que par le formulaire de Paramètres ; ici, « non vide » et « identique » suffisaient —
    // un mot de passe d'un seul caractère passait à la première connexion.

    [Fact]
    public async Task DefinirMotDePasseAsync_refuse_un_mot_de_passe_d_un_caractere_et_ne_juge_pas_la_confirmation()
    {
        var fake = new FakeUtilisateurRepository();
        var vm = new PremiereConnexionViewModel(fake) { NouveauMotDePasse = "a", ConfirmerMotDePasse = "b" };

        await vm.DefinirMotDePasseCommand.ExecuteAsync(null);

        Assert.Null(fake.DerniereDemande);
        Assert.Equal("Le nouveau mot de passe doit contenir au moins 12 caractères (il en a 1).", vm.NouveauMotDePasseErreur);
        Assert.Null(vm.ConfirmerMotDePasseErreur);
    }

    [Fact]
    public async Task DefinirMotDePasseAsync_refuse_de_garder_le_mot_de_passe_temporaire_comme_nouveau_mot_de_passe()
    {
        try
        {
            ContextePremiereConnexion.MotDePasseActuel = "TempPass123!Solide";
            var fake = new FakeUtilisateurRepository();
            var vm = new PremiereConnexionViewModel(fake) { NouveauMotDePasse = "TempPass123!Solide", ConfirmerMotDePasse = "TempPass123!Solide" };

            await vm.DefinirMotDePasseCommand.ExecuteAsync(null);

            Assert.Null(fake.DerniereDemande);
            Assert.Equal("Le nouveau mot de passe doit être différent de l'actuel.", vm.NouveauMotDePasseErreur);
        }
        finally
        {
            ContextePremiereConnexion.MotDePasseActuel = null;
        }
    }

    [Theory]
    [InlineData("123456789012")]
    [InlineData("aaaaaaaaaaaa")]
    [InlineData("Motdepasse2026!")]
    public async Task DefinirMotDePasseAsync_refuse_un_mot_de_passe_evident(string saisie)
    {
        var fake = new FakeUtilisateurRepository();
        var vm = new PremiereConnexionViewModel(fake) { NouveauMotDePasse = saisie, ConfirmerMotDePasse = saisie };

        await vm.DefinirMotDePasseCommand.ExecuteAsync(null);

        Assert.Null(fake.DerniereDemande);
        Assert.StartsWith("Ce mot de passe est trop simple", vm.NouveauMotDePasseErreur);
    }

    [Fact]
    public async Task DefinirMotDePasseAsync_affiche_un_message_de_regle_metier_du_service_tel_quel()
    {
        var fake = new FakeUtilisateurRepository { Echec = new GenieSoft.Domain.Exceptions.DomainException("Le nouveau mot de passe ne doit pas contenir votre identifiant.") };
        var vm = new PremiereConnexionViewModel(fake) { NouveauMotDePasse = "NouveauMotDePasseSolide1!", ConfirmerMotDePasse = "NouveauMotDePasseSolide1!" };
        var leve = false;
        vm.MotDePasseDefini += (_, _) => leve = true;

        await vm.DefinirMotDePasseCommand.ExecuteAsync(null);

        Assert.Equal("Le nouveau mot de passe ne doit pas contenir votre identifiant.", vm.ErreurServeur);
        Assert.False(leve);
        Assert.False(vm.EstEnCours);
    }

    [Fact]
    public async Task DefinirMotDePasseAsync_ne_laisse_sortir_aucune_exception_technique_ni_son_texte()
    {
        var fake = new FakeUtilisateurRepository { Echec = new InvalidOperationException("SQLite Error 14: 'unable to open database file'") };
        var vm = new PremiereConnexionViewModel(fake) { NouveauMotDePasse = "NouveauMotDePasseSolide1!", ConfirmerMotDePasse = "NouveauMotDePasseSolide1!" };

        await vm.DefinirMotDePasseCommand.ExecuteAsync(null);

        Assert.False(string.IsNullOrWhiteSpace(vm.ErreurServeur));
        Assert.DoesNotContain("SQLite", vm.ErreurServeur);
        Assert.False(vm.EstEnCours);
    }

    [AvaloniaFact]
    public void ConstructeurParameterless_resout_via_le_conteneur_sans_exception()
    {
        var vm = new PremiereConnexionViewModel();

        Assert.NotNull(vm);
    }

    /// <summary>Récupération assistée (lot 4) : le titulaire apprend, à sa connexion, que le support a réinitialisé son mot de passe.</summary>
    [Fact]
    public void Une_reinitialisation_par_le_support_est_annoncee_et_rien_sinon()
    {
        try
        {
            SessionUtilisateur.Ouvrir("jeton", Guid.NewGuid(), "Directeur Issa", [], doitChangerMotDePasse: true,
                reinitialiseParSupportLe: new DateTime(2026, 10, 25, 8, 30, 0, DateTimeKind.Utc));
            var annoncee = new PremiereConnexionViewModel(new FakeUtilisateurRepository());
            Assert.NotNull(annoncee.AvertissementSupport);
            Assert.Contains("support GénieSchool", annoncee.AvertissementSupport);

            SessionUtilisateur.Ouvrir("jeton", Guid.NewGuid(), "Enseignant", [], doitChangerMotDePasse: true);
            Assert.Null(new PremiereConnexionViewModel(new FakeUtilisateurRepository()).AvertissementSupport);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }
}
