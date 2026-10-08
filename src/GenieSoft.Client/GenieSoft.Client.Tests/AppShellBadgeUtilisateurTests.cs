using System;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using GenieSoft.Client.Controls;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Modals;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Couvre le badge utilisateur du pied de sidebar (Controls/AppShell,
/// RAPPORT.md) : nom/rôle/initiales dynamiques (jusqu'ici figés en dur sur
/// "Halima Garba"/"Secrétariat"/"HG"), "Mon profil" (navigation vers
/// Paramètres &gt; Compte et sécurité), bascule rapide de thème (ServiceTheme)
/// et "Se déconnecter". Collection séquentielle : SessionUtilisateur et
/// ServiceTheme sont des états statiques partagés par tout le processus de
/// test. fenetre.Close() obligatoire dans chaque test — même raison que
/// AppShellSyncFlyoutTests (désabonnement de EtatSynchronisation.Changed/
/// ServiceTheme.Changed, sans quoi un cycle de synchro ou un changement de
/// thème déclenché PLUS TARD par un autre test peut planter sur une instance
/// dont le test a oublié de fermer la fenêtre).</summary>
[Collection("État applicatif statique séquentiel")]
public class AppShellBadgeUtilisateurTests
{
    private static (AppShell Shell, Window Fenetre) CreerShell()
    {
        var shell = new AppShell { Content = new TextBlock { Text = "Contenu de démonstration" } };
        var fenetre = new Window { Width = 1200, Height = 900, Content = shell };
        fenetre.Show();
        fenetre.Measure(new Avalonia.Size(1200, 900));
        fenetre.Arrange(new Avalonia.Rect(0, 0, 1200, 900));
        return (shell, fenetre);
    }

    [AvaloniaFact]
    public void LeBadgeReflete_le_nom_le_role_et_les_initiales_de_lutilisateur_connecte()
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Halima Garba", [], roleAffiche: "Secrétariat");
        var (shell, fenetre) = CreerShell();
        try
        {
            Assert.Equal("Halima Garba", shell.NomUtilisateurAffiche);
            Assert.Equal("Secrétariat", shell.RoleUtilisateurAffiche);
            Assert.Equal("HG", shell.InitialesUtilisateur);
        }
        finally
        {
            SessionUtilisateur.Fermer();
            fenetre.Close();
        }
    }

    [AvaloniaFact]
    public void LeBadgeAfficheDesValeursNeutres_quand_personne_nest_connecte()
    {
        SessionUtilisateur.Fermer();
        var (shell, fenetre) = CreerShell();
        try
        {
            Assert.Equal("Utilisateur", shell.NomUtilisateurAffiche);
            Assert.Null(shell.RoleUtilisateurAffiche);
            Assert.Equal("?", shell.InitialesUtilisateur);
        }
        finally
        {
            fenetre.Close();
        }
    }

    [AvaloniaFact]
    public void LeBadgeAfficheAucunRole_pour_un_utilisateur_connecte_sans_role_attribue()
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Issa Kader", []);
        var (shell, fenetre) = CreerShell();
        try
        {
            Assert.Equal("Aucun rôle", shell.RoleUtilisateurAffiche);
        }
        finally
        {
            SessionUtilisateur.Fermer();
            fenetre.Close();
        }
    }

    [AvaloniaFact]
    public void VoirMonProfilCommand_pose_longlet_securite_et_navigue_vers_parametres()
    {
        var (shell, fenetre) = CreerShell();
        try
        {
            string? cible = null;
            shell.NavigationDemandee += (_, cle) => cible = cle;

            shell.VoirMonProfilCommand.Execute(null);

            Assert.Equal("parametres", cible);
            Assert.Equal("securite", ContexteParametres.OngletInitial);
        }
        finally
        {
            ContexteParametres.OngletInitial = null;
            fenetre.Close();
        }
    }

    [AvaloniaFact]
    public void BasculerThemeCommand_alterne_EstThemeSombre_et_son_libelle()
    {
        ServiceTheme.Definir("light");
        var (shell, fenetre) = CreerShell();
        try
        {
            Assert.False(shell.EstThemeSombre);
            Assert.Equal("Thème sombre", shell.LibelleBasculeTheme);

            shell.BasculerThemeCommand.Execute(null);

            Assert.True(shell.EstThemeSombre);
            Assert.Equal("Thème clair", shell.LibelleBasculeTheme);
        }
        finally
        {
            ServiceTheme.Definir("system");
            fenetre.Close();
        }
    }

    [AvaloniaFact]
    public async System.Threading.Tasks.Task SeDeconnecterCommand_demande_confirmation_puis_vide_la_session_et_navigue()
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test Local", []);
        var (shell, fenetre) = CreerShell();
        try
        {
            string? cible = null;
            shell.NavigationDemandee += (_, cle) => cible = cle;

            shell.SeDeconnecterCommand.Execute(null);
            var confirmation = Assert.IsType<ConfirmationViewModel>(ServiceModal.Instance.ModalActif);

            await confirmation.ConfirmerCommand.ExecuteAsync(null);

            Assert.False(SessionUtilisateur.EstConnecte);
            Assert.Equal("deconnexion", cible);
        }
        finally
        {
            if (ServiceModal.Instance.ModalActif is ConfirmationViewModel modalRestante)
                modalRestante.AnnulerCommand.Execute(null);
            SessionUtilisateur.Fermer();
            fenetre.Close();
        }
    }

    [AvaloniaFact]
    public async System.Threading.Tasks.Task SeDeconnecterCommand_ne_fait_rien_si_lutilisateur_annule()
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test Local", []);
        var (shell, fenetre) = CreerShell();
        try
        {
            string? cible = null;
            shell.NavigationDemandee += (_, cle) => cible = cle;

            shell.SeDeconnecterCommand.Execute(null);
            var confirmation = Assert.IsType<ConfirmationViewModel>(ServiceModal.Instance.ModalActif);

            confirmation.AnnulerCommand.Execute(null);
            await System.Threading.Tasks.Task.Delay(10);

            Assert.True(SessionUtilisateur.EstConnecte);
            Assert.Null(cible);
        }
        finally
        {
            SessionUtilisateur.Fermer();
            fenetre.Close();
        }
    }
}
