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
/// RAPPORT.md §62) : le champ "Mot de passe" et la carte "Rôles et accès" à
/// 10 cases ont disparu, Téléphone/Email sont réellement transmis, le mot de
/// passe temporaire généré par le serveur est affiché une seule fois puis la
/// fermeture explicite du panneau réinitialise le formulaire. Et l'audit RBAC
/// du 2026-10-07 : une ComboBox "Rôle" (réellement persistée cette fois) est
/// redevenue obligatoire.
/// </summary>
[Collection("État applicatif statique séquentiel")]
public class UtilisateursNouveauViewModelTests
{
    private static readonly RoleApiDto RoleSecretariat = new(Guid.NewGuid(), "SECRETARIAT", "Secrétariat", null, true);
    private static readonly RoleApiDto RoleEnseignant = new(Guid.NewGuid(), "ENSEIGNANT", "Enseignant", null, true);

    private sealed class FakeUtilisateurRepository : IUtilisateurRepository
    {
        public CreerUtilisateurApiRequest? DerniereRequete { get; private set; }
        public string MotDePasseARenvoyer { get; set; } = "MotDePasseGenere123!";
        public Exception? ExceptionAJeter { get; set; }

        public Task<IReadOnlyList<UtilisateurApiDto>> ObtenirUtilisateursAsync(CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerMonMotDePasseAsync(ChangerMotDePasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task<string> ReinitialiserMotDePasseAsync(Guid utilisateurId, string motDePasseAdministrateur, CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerStatutActifAsync(Guid utilisateurId, bool actif, CancellationToken ct) => throw new NotSupportedException();
        public Task AssignerRoleAsync(Guid utilisateurId, Guid roleId, CancellationToken ct) => throw new NotSupportedException();

        public Task<CreerUtilisateurResultat> CreerUtilisateurAsync(CreerUtilisateurApiRequest requete, CancellationToken ct)
        {
            DerniereRequete = requete;
            if (ExceptionAJeter is { } ex) throw ex;
            return Task.FromResult(new CreerUtilisateurResultat(Guid.NewGuid(), MotDePasseARenvoyer));
        }
    }

    private sealed class FakeRoleRepository : IRoleRepository
    {
        public Task<IReadOnlyList<RoleApiDto>> ObtenirRolesAsync(CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<RoleApiDto>>([RoleSecretariat, RoleEnseignant]);
    }

    /// <summary>ChargerRolesAsync (fire-and-forget dans le constructeur) complète de façon
    /// synchrone ici : FakeRoleRepository renvoie une tâche déjà terminée, donc RolesDisponibles
    /// est déjà peuplé au retour du constructeur — pas besoin d'attendre.</summary>
    private static UtilisateursNouveauViewModel CreerViewModel(IUtilisateurRepository fake) =>
        new(fake, new FakeRoleRepository());

    [Fact]
    public async Task Creer_transmet_telephone_et_email_et_affiche_le_mot_de_passe_genere()
    {
        var fake = new FakeUtilisateurRepository { MotDePasseARenvoyer = "Genere123Secret!" };
        var vm = CreerViewModel(fake);
        vm.NomComplet = "Rabi Idrissa";
        vm.Telephone = "+227 90000000";
        vm.Email = "rabi.idrissa@ecole.ne";
        vm.RoleSelectionne = RoleSecretariat;

        await vm.CreerCommand.ExecuteAsync(null);

        Assert.Equal("rabi.idrissa", fake.DerniereRequete!.NomUtilisateur);
        Assert.Equal(RoleSecretariat.Id, fake.DerniereRequete.RoleId);
        Assert.Equal("+227 90000000", fake.DerniereRequete.Telephone);
        Assert.Equal("rabi.idrissa@ecole.ne", fake.DerniereRequete.Email);
        Assert.Equal("Genere123Secret!", vm.MotDePasseGenere);
        Assert.Equal("Rabi Idrissa", vm.NomCompletCree);
        Assert.Equal("rabi.idrissa", vm.IdentifiantCree);
    }

    [Fact]
    public async Task Creer_expose_lidentifiant_reellement_saisi_meme_modifie_manuellement()
    {
        // Point 3.1 de l'audit : si l'administrateur a modifié l'identifiant suggéré, le
        // panneau de succès doit refléter ce qu'il a réellement saisi (ce qui est transmis à
        // l'Api), pas une valeur recalculée depuis le nom complet.
        var fake = new FakeUtilisateurRepository();
        var vm = CreerViewModel(fake);
        vm.NomComplet = "Rabi Idrissa";
        vm.Identifiant = "r.idrissa2";
        vm.RoleSelectionne = RoleSecretariat;

        await vm.CreerCommand.ExecuteAsync(null);

        Assert.Equal("r.idrissa2", fake.DerniereRequete!.NomUtilisateur);
        Assert.Equal("r.idrissa2", vm.IdentifiantCree);
        Assert.Equal("Rabi Idrissa", vm.NomCompletCree);
    }

    [Fact]
    public async Task Creer_sans_telephone_ni_email_transmet_null()
    {
        var fake = new FakeUtilisateurRepository();
        var vm = CreerViewModel(fake);
        vm.NomComplet = "Sans Contact";
        vm.RoleSelectionne = RoleSecretariat;

        await vm.CreerCommand.ExecuteAsync(null);

        Assert.Null(fake.DerniereRequete!.Telephone);
        Assert.Null(fake.DerniereRequete.Email);
    }

    [Fact]
    public async Task Creer_refuse_un_email_invalide_sans_appeler_lApi()
    {
        var fake = new FakeUtilisateurRepository();
        var vm = CreerViewModel(fake);
        vm.NomComplet = "Test Email";
        vm.Email = "pas-un-email";
        vm.RoleSelectionne = RoleSecretariat;

        await vm.CreerCommand.ExecuteAsync(null);

        Assert.NotNull(vm.EmailErreur);
        Assert.Null(fake.DerniereRequete);
    }

    [Fact]
    public async Task Creer_refuse_sans_role_selectionne_sans_appeler_lApi()
    {
        var fake = new FakeUtilisateurRepository();
        var vm = CreerViewModel(fake);
        vm.NomComplet = "Sans Role";

        await vm.CreerCommand.ExecuteAsync(null);

        Assert.NotNull(vm.RoleErreur);
        Assert.Null(fake.DerniereRequete);
    }

    [Fact]
    public async Task Creer_echoue_affiche_un_message_dedie_et_ne_vide_pas_le_formulaire()
    {
        var fake = new FakeUtilisateurRepository { ExceptionAJeter = new AppelApiEchoueException("Ce nom d'utilisateur est déjà pris.") };
        var vm = CreerViewModel(fake);
        vm.NomComplet = "Doublon Test";
        vm.RoleSelectionne = RoleSecretariat;

        await vm.CreerCommand.ExecuteAsync(null);

        Assert.Contains("Impossible de créer l'utilisateur", vm.StatutFormulaire);
        Assert.Null(vm.MotDePasseGenere);
        Assert.Equal("Doublon Test", vm.NomComplet);
    }

    [Fact]
    public async Task FermerPanneauMotDePasse_reinitialise_le_formulaire()
    {
        var fake = new FakeUtilisateurRepository();
        var vm = CreerViewModel(fake);
        vm.NomComplet = "Rabi Idrissa";
        vm.Telephone = "+227 90000000";
        vm.Email = "rabi.idrissa@ecole.ne";
        vm.RoleSelectionne = RoleSecretariat;
        await vm.CreerCommand.ExecuteAsync(null);

        vm.FermerPanneauMotDePasseCommand.Execute(null);

        Assert.Null(vm.MotDePasseGenere);
        Assert.Null(vm.NomCompletCree);
        Assert.Null(vm.IdentifiantCree);
        Assert.Equal(string.Empty, vm.NomComplet);
        Assert.Equal(string.Empty, vm.Identifiant);
        Assert.Equal(string.Empty, vm.Telephone);
        Assert.Equal(string.Empty, vm.Email);
        Assert.Null(vm.RoleSelectionne);
    }

    [Fact]
    public void Annuler_demande_la_navigation_vers_la_liste()
    {
        var vm = CreerViewModel(new FakeUtilisateurRepository());
        string? ecranDemande = null;
        vm.NavigationDemandee += (_, ecran) => ecranDemande = ecran;

        vm.AnnulerCommand.Execute(null);

        Assert.Equal("utilisateurs", ecranDemande);
    }

    [Fact]
    public void Sans_permission_utilisateur_le_formulaire_pose_un_message_de_refus_sans_charger_les_roles()
    {
        SessionUtilisateur.Ouvrir("jeton", Guid.NewGuid(), "Test", ["eleve.consulter"]);
        try
        {
            var vm = new UtilisateursNouveauViewModel(new FakeUtilisateurRepository(), new FakeRoleRepository());

            Assert.Equal("Vous n'avez pas le droit de consulter cet écran. Demandez à un administrateur de le faire.", vm.AccesRefuseMessage);
            Assert.Empty(vm.RolesDisponibles);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public void NomComplet_genere_lidentifiant_tant_quil_nest_pas_modifie_manuellement()
    {
        var vm = CreerViewModel(new FakeUtilisateurRepository());
        vm.NomComplet = "Rabi Idrissa";

        Assert.Equal("rabi.idrissa", vm.Identifiant);
    }

    [Fact]
    public async Task Un_acces_enseignant_sans_fiche_choisie_est_refuse_avec_un_message_clair()
    {
        var fake = new FakeUtilisateurRepository();
        var vm = CreerViewModel(fake);
        vm.NomComplet = "Awa Diallo";
        vm.RoleSelectionne = RoleEnseignant;

        await vm.CreerCommand.ExecuteAsync(null);

        Assert.Null(fake.DerniereRequete);
        Assert.False(string.IsNullOrWhiteSpace(vm.EnseignantErreur));
    }
}
