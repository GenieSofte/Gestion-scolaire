using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Modals;
using GenieSoft.Client.Views.Modals;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Modale « Réinitialiser le mot de passe » : l'administrateur confirme avec SON mot de passe, revérifié par le serveur.</summary>
[Collection("État applicatif statique séquentiel")]
public class ReinitialiserMotDePasseViewModelTests
{
    private sealed class FauxUtilisateurs : IUtilisateurRepository
    {
        public Exception? Echec { get; set; }
        public List<string> MotsDePasseRecus { get; } = [];

        public Task<string> ReinitialiserMotDePasseAsync(Guid utilisateurId, string motDePasseAdministrateur, CancellationToken ct)
        {
            MotsDePasseRecus.Add(motDePasseAdministrateur);
            return Echec is { } e ? Task.FromException<string>(e) : Task.FromResult("Temporaire-ABCD-2345");
        }

        public Task<IReadOnlyList<UtilisateurApiDto>> ObtenirUtilisateursAsync(CancellationToken ct) => throw new NotSupportedException();
        public Task<CreerUtilisateurResultat> CreerUtilisateurAsync(CreerUtilisateurApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerMonMotDePasseAsync(ChangerMotDePasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerStatutActifAsync(Guid utilisateurId, bool actif, CancellationToken ct) => throw new NotSupportedException();
        public Task AssignerRoleAsync(Guid utilisateurId, Guid roleId, CancellationToken ct) => throw new NotSupportedException();
    }

    private static (ReinitialiserMotDePasseViewModel vm, Task<string?> resultat, FauxUtilisateurs service) Ouvrir(Exception? echec = null)
    {
        var service = new FauxUtilisateurs { Echec = echec };
        var vm = new ReinitialiserMotDePasseViewModel(Guid.NewGuid(), "Aïcha Moussa", service);
        var resultat = ServiceModal.Instance.OuvrirAsync(vm);
        return (vm, resultat, service);
    }

    private static void Fermer(ReinitialiserMotDePasseViewModel vm)
    {
        if (ServiceModal.Instance.ModalActif == vm) vm.AnnulerCommand.Execute(null);
    }

    [Fact]
    public async Task Sans_mot_de_passe_rien_n_est_envoye_et_le_champ_le_demande()
    {
        var (vm, _, service) = Ouvrir();
        try
        {
            await vm.ConfirmerCommand.ExecuteAsync(null);

            Assert.Empty(service.MotsDePasseRecus);
            Assert.Equal("Saisissez votre mot de passe pour confirmer.", vm.ErreurMotDePasse);
            Assert.Same(vm, ServiceModal.Instance.ModalActif);
        }
        finally { Fermer(vm); }
    }

    [Fact]
    public async Task Avec_le_bon_mot_de_passe_la_modale_rend_le_mot_de_passe_temporaire()
    {
        var (vm, resultat, service) = Ouvrir();
        vm.MotDePasseAdministrateur = "MotDePasseAdmin-2026";

        await vm.ConfirmerCommand.ExecuteAsync(null);

        Assert.Equal("Temporaire-ABCD-2345", await resultat);
        Assert.Equal(["MotDePasseAdmin-2026"], service.MotsDePasseRecus);
        Assert.Equal(string.Empty, vm.MotDePasseAdministrateur);
    }

    /// <summary>Refus du serveur (400) : la modale reste ouverte, le message va SOUS le champ et la saisie est effacée pour un nouvel essai.</summary>
    [Fact]
    public async Task Un_mot_de_passe_refuse_reste_dans_la_modale_avec_le_message_sous_le_champ()
    {
        var (vm, resultat, _) = Ouvrir(new AppelApiEchoueException("Votre mot de passe est incorrect : la réinitialisation n'a pas été faite.", 400));
        try
        {
            vm.MotDePasseAdministrateur = "mauvais";
            await vm.ConfirmerCommand.ExecuteAsync(null);

            Assert.False(resultat.IsCompleted);
            Assert.Equal("Votre mot de passe est incorrect : la réinitialisation n'a pas été faite.", vm.ErreurMotDePasse);
            Assert.Null(vm.MessageErreur);
            Assert.Equal(string.Empty, vm.MotDePasseAdministrateur);

            vm.MotDePasseAdministrateur = "x";
            Assert.Null(vm.ErreurMotDePasse);
        }
        finally { Fermer(vm); }
    }

    [Fact]
    public async Task Une_autre_erreur_du_serveur_s_affiche_dans_le_bandeau_et_non_sous_le_champ()
    {
        var (vm, _, _) = Ouvrir(new AppelApiEchoueException("Vous n'avez pas la permission nécessaire pour cette action.", 403));
        try
        {
            vm.MotDePasseAdministrateur = "MotDePasseAdmin-2026";
            await vm.ConfirmerCommand.ExecuteAsync(null);

            Assert.Equal("Vous n'avez pas la permission nécessaire pour cette action.", vm.MessageErreur);
            Assert.Null(vm.ErreurMotDePasse);
        }
        finally { Fermer(vm); }
    }

    [Fact]
    public async Task Annuler_rend_null_sans_rien_envoyer()
    {
        var (vm, resultat, service) = Ouvrir();
        vm.MotDePasseAdministrateur = "commence-a-taper";

        vm.AnnulerCommand.Execute(null);

        Assert.Null(await resultat);
        Assert.Empty(service.MotsDePasseRecus);
        Assert.Equal(string.Empty, vm.MotDePasseAdministrateur);
    }

    /// <summary>Rendu réel : le mot de passe est masqué, l'œil est relié, et la modale tient dans un écran étroit.</summary>
    [AvaloniaFact]
    public void La_vue_masque_le_mot_de_passe_et_tient_dans_un_ecran_etroit()
    {
        var vm = new ReinitialiserMotDePasseViewModel(Guid.NewGuid(), "Aïcha Moussa", new FauxUtilisateurs());
        var vue = new ReinitialiserMotDePasseView { DataContext = vm };
        var fenetre = new Window { Width = 360, Height = 700, Content = vue };
        fenetre.Show();
        try
        {
            vm.MotDePasseAdministrateur = "Secret-2026";
            for (var i = 0; i < 3; i++) fenetre.UpdateLayout();

            var saisie = vue.GetVisualDescendants().OfType<TextBox>().Single();
            Assert.NotEqual('\0', saisie.PasswordChar);
            Assert.Single(vue.GetVisualDescendants().OfType<Button>(), b => ReferenceEquals(b.Command, vm.BasculerVisibiliteMotDePasseCommand));
            var carte = vue.GetVisualDescendants().OfType<Border>().First();
            Assert.True(carte.Bounds.Width <= 360, $"La modale déborde : {carte.Bounds.Width} px pour un écran de 360 px.");
        }
        finally
        {
            fenetre.Close();
        }
    }
}
