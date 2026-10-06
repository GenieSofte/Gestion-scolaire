using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Utilisateurs;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Couvre la réécriture du 2026-10-06 (audit équipe pluridisciplinaire,
/// RAPPORT.md §62) : le champ "Mot de passe" et la carte "Rôles et accès"
/// ont disparu, Téléphone/Email sont réellement transmis, le mot de passe
/// temporaire généré par le serveur est affiché une seule fois puis la
/// fermeture explicite du panneau réinitialise le formulaire.
/// </summary>
[Collection("État applicatif statique séquentiel")]
public class UtilisateursNouveauViewModelTests
{
    private sealed class FakeUtilisateurRepository : IUtilisateurRepository
    {
        public CreerUtilisateurApiRequest? DerniereRequete { get; private set; }
        public string MotDePasseARenvoyer { get; set; } = "MotDePasseGenere123!";
        public Exception? ExceptionAJeter { get; set; }

        public Task<IReadOnlyList<UtilisateurApiDto>> ObtenirUtilisateursAsync(CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerMonMotDePasseAsync(ChangerMotDePasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task<string> ReinitialiserMotDePasseAsync(Guid utilisateurId, CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerStatutActifAsync(Guid utilisateurId, bool actif, CancellationToken ct) => throw new NotSupportedException();

        public Task<CreerUtilisateurResultat> CreerUtilisateurAsync(CreerUtilisateurApiRequest requete, CancellationToken ct)
        {
            DerniereRequete = requete;
            if (ExceptionAJeter is { } ex) throw ex;
            return Task.FromResult(new CreerUtilisateurResultat(Guid.NewGuid(), MotDePasseARenvoyer));
        }
    }

    [Fact]
    public async Task Creer_transmet_telephone_et_email_et_affiche_le_mot_de_passe_genere()
    {
        var fake = new FakeUtilisateurRepository { MotDePasseARenvoyer = "Genere123Secret!" };
        var vm = new UtilisateursNouveauViewModel(fake)
        {
            NomComplet = "Rabi Idrissa",
            Telephone = "+227 90000000",
            Email = "rabi.idrissa@ecole.ne",
        };

        await vm.CreerCommand.ExecuteAsync(null);

        Assert.Equal("rabi.idrissa", fake.DerniereRequete!.NomUtilisateur);
        Assert.Equal("+227 90000000", fake.DerniereRequete.Telephone);
        Assert.Equal("rabi.idrissa@ecole.ne", fake.DerniereRequete.Email);
        Assert.Equal("Genere123Secret!", vm.MotDePasseGenere);
        Assert.Equal("Rabi Idrissa", vm.NomUtilisateurCree);
    }

    [Fact]
    public async Task Creer_sans_telephone_ni_email_transmet_null()
    {
        var fake = new FakeUtilisateurRepository();
        var vm = new UtilisateursNouveauViewModel(fake) { NomComplet = "Sans Contact" };

        await vm.CreerCommand.ExecuteAsync(null);

        Assert.Null(fake.DerniereRequete!.Telephone);
        Assert.Null(fake.DerniereRequete.Email);
    }

    [Fact]
    public async Task Creer_refuse_un_email_invalide_sans_appeler_lApi()
    {
        var fake = new FakeUtilisateurRepository();
        var vm = new UtilisateursNouveauViewModel(fake) { NomComplet = "Test Email", Email = "pas-un-email" };

        await vm.CreerCommand.ExecuteAsync(null);

        Assert.NotNull(vm.EmailErreur);
        Assert.Null(fake.DerniereRequete);
    }

    [Fact]
    public async Task Creer_echoue_affiche_un_message_dedie_et_ne_vide_pas_le_formulaire()
    {
        var fake = new FakeUtilisateurRepository { ExceptionAJeter = new AppelApiEchoueException("Ce nom d'utilisateur est déjà pris.") };
        var vm = new UtilisateursNouveauViewModel(fake) { NomComplet = "Doublon Test" };

        await vm.CreerCommand.ExecuteAsync(null);

        Assert.Contains("Impossible de créer l'utilisateur", vm.StatutFormulaire);
        Assert.Null(vm.MotDePasseGenere);
        Assert.Equal("Doublon Test", vm.NomComplet);
    }

    [Fact]
    public async Task FermerPanneauMotDePasse_reinitialise_le_formulaire()
    {
        var fake = new FakeUtilisateurRepository();
        var vm = new UtilisateursNouveauViewModel(fake)
        {
            NomComplet = "Rabi Idrissa",
            Telephone = "+227 90000000",
            Email = "rabi.idrissa@ecole.ne",
        };
        await vm.CreerCommand.ExecuteAsync(null);

        vm.FermerPanneauMotDePasseCommand.Execute(null);

        Assert.Null(vm.MotDePasseGenere);
        Assert.Null(vm.NomUtilisateurCree);
        Assert.Equal(string.Empty, vm.NomComplet);
        Assert.Equal(string.Empty, vm.Identifiant);
        Assert.Equal(string.Empty, vm.Telephone);
        Assert.Equal(string.Empty, vm.Email);
    }

    [Fact]
    public void Annuler_demande_la_navigation_vers_la_liste()
    {
        var vm = new UtilisateursNouveauViewModel(new FakeUtilisateurRepository());
        string? ecranDemande = null;
        vm.NavigationDemandee += (_, ecran) => ecranDemande = ecran;

        vm.AnnulerCommand.Execute(null);

        Assert.Equal("utilisateurs", ecranDemande);
    }

    [Fact]
    public void NomComplet_genere_lidentifiant_tant_quil_nest_pas_modifie_manuellement()
    {
        var vm = new UtilisateursNouveauViewModel(new FakeUtilisateurRepository()) { NomComplet = "Rabi Idrissa" };

        Assert.Equal("rabi.idrissa", vm.Identifiant);
    }
}
