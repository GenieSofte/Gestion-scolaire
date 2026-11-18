using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Headless.XUnit;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Modals;
using GenieSoft.Client.ViewModels.Utilisateurs;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Couvre le recâblage du 2026-09-22 (identité réelle via ContexteFicheUtilisateur)
/// et la réécriture du 2026-10-06 (RAPPORT.md §62) : Téléphone/Email/Dernière
/// connexion/Tentatives d'échec/Verrouillé sont désormais réels, et
/// Désactiver/Réactiver + Réinitialiser le mot de passe sont désormais câblés.
/// </summary>
[Collection("État applicatif statique séquentiel")]
public class UtilisateursFicheViewModelTests
{
    private static readonly Guid IdUtilisateur = Guid.NewGuid();

    private sealed class FakeUtilisateurRepository : IUtilisateurRepository
    {
        public bool? DernierStatutDemande { get; private set; }
        public int NombreAppelsReinitialiser { get; private set; }
        public string MotDePasseARenvoyer { get; set; } = "MotDePasseGenere123!";
        public Exception? ExceptionAJeter { get; set; }

        public Task<IReadOnlyList<UtilisateurApiDto>> ObtenirUtilisateursAsync(CancellationToken ct) => throw new NotSupportedException();
        public Task<CreerUtilisateurResultat> CreerUtilisateurAsync(CreerUtilisateurApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerMonMotDePasseAsync(ChangerMotDePasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();

        public string? DernierMotDePasseAdministrateur { get; private set; }

        public Task<string> ReinitialiserMotDePasseAsync(Guid utilisateurId, string motDePasseAdministrateur, CancellationToken ct)
        {
            NombreAppelsReinitialiser++;
            DernierMotDePasseAdministrateur = motDePasseAdministrateur;
            if (ExceptionAJeter is { } ex) throw ex;
            return Task.FromResult(MotDePasseARenvoyer);
        }

        public Task ChangerStatutActifAsync(Guid utilisateurId, bool actif, CancellationToken ct)
        {
            DernierStatutDemande = actif;
            if (ExceptionAJeter is { } ex) throw ex;
            return Task.CompletedTask;
        }

        public Task AssignerRoleAsync(Guid utilisateurId, Guid roleId, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeRoleRepository : IRoleRepository
    {
        public Task<IReadOnlyList<RoleApiDto>> ObtenirRolesAsync(CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<RoleApiDto>>([]);
    }

    private static UtilisateurLigne CreerLigne(bool actif = true) => new(
        IdUtilisateur, "Halima Issoufou", "halima.issoufou", actif,
        "+227 90000000", "halima.issoufou@ecole.ne", new DateTime(2026, 10, 1, 8, 0, 0, DateTimeKind.Utc), 2, null);

    /// <summary>RAPPORT.md §154 : sur la fiche de l'administrateur principal, un autre administrateur ne voit ni « Changer de rôle »,
    /// ni « Réinitialiser », ni « Désactiver » ; le principal, sur sa propre fiche, voit seulement « Transmettre ».</summary>
    [Fact]
    public void Fiche_de_l_administrateur_principal_ne_propose_que_ce_qui_est_permis()
    {
        string[] droits = [CodesPermission.UtilisateurConsulter, CodesPermission.UtilisateurModifier, CodesPermission.UtilisateurDesactiver];
        UtilisateurLigne Principal() => new(IdUtilisateur, "Halima Issoufou", "halima.issoufou", true, estAdministrateurPrincipal: true);
        try
        {
            SessionUtilisateur.Ouvrir("jeton", Guid.NewGuid(), "Autre administrateur", droits);
            ContexteFicheUtilisateur.Prochain = Principal();
            var vueParUnAutre = new UtilisateursFicheViewModel(new FakeUtilisateurRepository(), new FakeRoleRepository());
            Assert.False(vueParUnAutre.AfficherChangerRole);
            Assert.False(vueParUnAutre.AfficherReinitialiser);
            Assert.False(vueParUnAutre.AfficherBasculerActif);
            Assert.False(vueParUnAutre.AfficherTransmettre);
            Assert.NotNull(vueParUnAutre.MessageProtection);

            SessionUtilisateur.Ouvrir("jeton", IdUtilisateur, "Halima Issoufou", droits);
            ContexteFicheUtilisateur.Prochain = Principal();
            var saPropreFiche = new UtilisateursFicheViewModel(new FakeUtilisateurRepository(), new FakeRoleRepository());
            Assert.False(saPropreFiche.AfficherChangerRole);
            Assert.True(saPropreFiche.AfficherReinitialiser);
            Assert.True(saPropreFiche.AfficherTransmettre);

            ContexteFicheUtilisateur.Prochain = CreerLigne();
            SessionUtilisateur.Ouvrir("jeton", Guid.NewGuid(), "Autre administrateur", droits);
            var compteOrdinaire = new UtilisateursFicheViewModel(new FakeUtilisateurRepository(), new FakeRoleRepository());
            Assert.True(compteOrdinaire.AfficherChangerRole);
            Assert.True(compteOrdinaire.AfficherBasculerActif);
            Assert.Null(compteOrdinaire.MessageProtection);
        }
        finally
        {
            ContexteFicheUtilisateur.Prochain = null;
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public void ConsommeLeContexteEtExposeLIdentiteReelle()
    {
        ContexteFicheUtilisateur.Prochain = null;
        try
        {
            ContexteFicheUtilisateur.Prochain = CreerLigne();

            var vm = new UtilisateursFicheViewModel(new FakeUtilisateurRepository(), new FakeRoleRepository());

            // Le contexte doit être consommé et remis à null par le constructeur.
            Assert.Null(ContexteFicheUtilisateur.Prochain);
            Assert.Equal("Halima Issoufou", vm.NomAffiche);
            Assert.Equal("HI", vm.InitialesAffichees);
            Assert.Equal("halima.issoufou", vm.IdentifiantAffiche);
            Assert.True(vm.ActifAffiche);
            Assert.Equal("Actif", vm.StatutAffiche);
            Assert.Equal("+227 90000000", vm.TelephoneAffiche);
            Assert.Equal("halima.issoufou@ecole.ne", vm.EmailAffiche);
            Assert.Equal("2", vm.TentativesEchecAffichees);
            Assert.Equal("Halima Issoufou", vm.FilAriane[1].Texte);
        }
        finally
        {
            ContexteFicheUtilisateur.Prochain = null;
        }
    }

    [Fact]
    public void RetombeSurLUtilisateurDeDemonstrationSiAucunContexte()
    {
        ContexteFicheUtilisateur.Prochain = null;

        var vm = new UtilisateursFicheViewModel(new FakeUtilisateurRepository(), new FakeRoleRepository());

        Assert.Equal("Amadou Souley", vm.NomAffiche);
        Assert.Equal("amadou.souley", vm.IdentifiantAffiche);
        Assert.True(vm.ActifAffiche);
        Assert.Equal("Non renseigné", vm.TelephoneAffiche);
        Assert.Equal("Jamais connecté", vm.DerniereConnexionAffichee);
    }

    [Fact]
    public void RetourDemandeLaNavigationVersLaListe()
    {
        ContexteFicheUtilisateur.Prochain = null;
        var vm = new UtilisateursFicheViewModel(new FakeUtilisateurRepository(), new FakeRoleRepository());
        string? ecranDemande = null;
        vm.NavigationDemandee += (_, ecran) => ecranDemande = ecran;

        vm.RetourCommand.Execute(null);

        Assert.Equal("utilisateurs", ecranDemande);
    }

    [Fact]
    public void SignalerMotDePasseCopieBasculeMotDePasseCopie()
    {
        ContexteFicheUtilisateur.Prochain = null;
        var vm = new UtilisateursFicheViewModel(new FakeUtilisateurRepository(), new FakeRoleRepository());

        vm.SignalerMotDePasseCopie();

        Assert.True(vm.MotDePasseCopie);
    }

    [Fact]
    public void FermerPanneauMotDePasseReinitialiseLEtat()
    {
        ContexteFicheUtilisateur.Prochain = null;
        var vm = new UtilisateursFicheViewModel(new FakeUtilisateurRepository(), new FakeRoleRepository());
        vm.SignalerMotDePasseCopie();

        vm.FermerPanneauMotDePasseCommand.Execute(null);

        Assert.Null(vm.MotDePasseGenere);
        Assert.False(vm.MotDePasseCopie);
    }

    [Fact]
    public async Task BasculerActifDesactiveApresConfirmation()
    {
        ContexteFicheUtilisateur.Prochain = null;
        try
        {
            ContexteFicheUtilisateur.Prochain = CreerLigne(actif: true);
            var fake = new FakeUtilisateurRepository();
            var vm = new UtilisateursFicheViewModel(fake, new FakeRoleRepository());

            var tache = vm.BasculerActifCommand.ExecuteAsync(null);
            var modal = Assert.IsType<ConfirmationViewModel>(ServiceModal.Instance.ModalActif);
            await modal.ConfirmerCommand.ExecuteAsync(null);
            await tache;

            Assert.Equal(false, fake.DernierStatutDemande);
            Assert.False(vm.ActifAffiche);
        }
        finally
        {
            if (ServiceModal.Instance.ModalActif is ConfirmationViewModel m) m.AnnulerCommand.Execute(null);
            ContexteFicheUtilisateur.Prochain = null;
        }
    }

    [Fact]
    public async Task ReinitialiserMotDePasseAfficheLeMotDePasseGenereApresConfirmation()
    {
        ContexteFicheUtilisateur.Prochain = null;
        try
        {
            ContexteFicheUtilisateur.Prochain = CreerLigne();
            var fake = new FakeUtilisateurRepository { MotDePasseARenvoyer = "Nouveau123Genere!" };
            var vm = new UtilisateursFicheViewModel(fake, new FakeRoleRepository());

            var tache = vm.ReinitialiserMotDePasseCommand.ExecuteAsync(null);
            var modal = Assert.IsType<ReinitialiserMotDePasseViewModel>(ServiceModal.Instance.ModalActif);
            modal.MotDePasseAdministrateur = "MotDePasseAdmin-2026";
            await modal.ConfirmerCommand.ExecuteAsync(null);
            await tache;

            Assert.Equal(1, fake.NombreAppelsReinitialiser);
            Assert.Equal("MotDePasseAdmin-2026", fake.DernierMotDePasseAdministrateur);
            Assert.Equal("Nouveau123Genere!", vm.MotDePasseGenere);
        }
        finally
        {
            if (ServiceModal.Instance.ModalActif is ReinitialiserMotDePasseViewModel m) m.AnnulerCommand.Execute(null);
            ContexteFicheUtilisateur.Prochain = null;
        }
    }

    [Fact]
    public void BasculerActifEstDesactiveSurSonProprePompte()
    {
        ContexteFicheUtilisateur.Prochain = null;
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", IdUtilisateur, "Test", [CodesPermission.UtilisateurConsulter]);
            ContexteFicheUtilisateur.Prochain = CreerLigne(actif: true);
            var vm = new UtilisateursFicheViewModel(new FakeUtilisateurRepository(), new FakeRoleRepository());

            Assert.True(vm.EstCompteConnecte);
            Assert.False(vm.BasculerActifCommand.CanExecute(null));
        }
        finally
        {
            SessionUtilisateur.Fermer();
            ContexteFicheUtilisateur.Prochain = null;
        }
    }

    [Fact]
    public void Sans_permission_utilisateur_la_fiche_pose_un_message_de_refus()
    {
        SessionUtilisateur.Ouvrir("jeton", Guid.NewGuid(), "Test", ["eleve.consulter"]);
        try
        {
            var vm = new UtilisateursFicheViewModel(new FakeUtilisateurRepository(), new FakeRoleRepository());

            Assert.Equal("Vous n'avez pas le droit de consulter cet écran. Demandez à un administrateur de le faire.", vm.AccesRefuseMessage);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public void Avec_permission_utilisateur_la_fiche_naffiche_aucun_message_de_refus()
    {
        SessionUtilisateur.Ouvrir("jeton", Guid.NewGuid(), "Test", [CodesPermission.UtilisateurConsulter]);
        try
        {
            var vm = new UtilisateursFicheViewModel(new FakeUtilisateurRepository(), new FakeRoleRepository());

            Assert.Null(vm.AccesRefuseMessage);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [AvaloniaFact]
    public void ConstructeurParameterless_resout_via_le_conteneur_sans_exception()
    {
        ContexteFicheUtilisateur.Prochain = null;
        var vm = new UtilisateursFicheViewModel();

        Assert.NotNull(vm);
    }

    /// <summary>Boutons d'écriture masqués sans le droit du service local (2026-10-30) : un compte qui consulte ne voit pas ce qu'il ne peut pas faire.</summary>
    [Fact]
    public void Role_mot_de_passe_et_desactivation_sont_masques_sans_leur_droit()
    {
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var vm = new UtilisateursFicheViewModel(new FakeUtilisateurRepository(), new FakeRoleRepository());
            Assert.False(vm.PeutModifierCompte);
            Assert.False(vm.PeutDesactiverCompte);

            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", [CodesPermission.UtilisateurModifier, CodesPermission.UtilisateurDesactiver]);
            vm = new UtilisateursFicheViewModel(new FakeUtilisateurRepository(), new FakeRoleRepository());
            Assert.True(vm.PeutModifierCompte);
            Assert.True(vm.PeutDesactiverCompte);
        }
        finally { SessionUtilisateur.Fermer(); }
    }
}
