using System;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using GenieSoft.Client.Controls;
using GenieSoft.Client.Services;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Couvre le masquage des items "Finances"/"Utilisateurs" de la sidebar selon le rôle
/// connecté (2026-10-17, sous-projet 1 du masquage d'écrans sensibles). Même collection
/// séquentielle et même patron de fenêtre que AppShellBadgeUtilisateurTests : SessionUtilisateur
/// est un état statique partagé.</summary>
[Collection("État applicatif statique séquentiel")]
public class AppShellVisibiliteEcransTests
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

    private static bool AItem(AppShell shell, string cle) =>
        shell.NavGroups.SelectMany(g => g.Elements).Any(e => e.Cle == cle);

    [AvaloniaTheory]
    [InlineData("comptable", true)]
    [InlineData("secretariat", false)]
    [InlineData("enseignant", false)]
    [InlineData("vie-scolaire", false)]
    public void Finances_est_visible_seulement_pour_comptable(string role, bool attendu)
    {
        var permissions = role switch
        {
            "comptable" => new[] { CodesPermission.PaiementConsulter, CodesPermission.DepenseConsulter },
            _ => Array.Empty<string>(),
        };
        SessionUtilisateur.Ouvrir("jeton", Guid.NewGuid(), "Test", permissions);
        var (shell, fenetre) = CreerShell();
        try
        {
            Assert.Equal(attendu, AItem(shell, "finances"));
        }
        finally
        {
            SessionUtilisateur.Fermer();
            fenetre.Close();
        }
    }

    [AvaloniaFact]
    public void Utilisateurs_est_masque_pour_tous_les_roles_non_admin()
    {
        SessionUtilisateur.Ouvrir("jeton", Guid.NewGuid(), "Test", [CodesPermission.PaiementConsulter, CodesPermission.DepenseConsulter]);
        var (shell, fenetre) = CreerShell();
        try
        {
            Assert.False(AItem(shell, "utilisateurs"));
        }
        finally
        {
            SessionUtilisateur.Fermer();
            fenetre.Close();
        }
    }

    [AvaloniaFact]
    public void Finances_et_Utilisateurs_restent_visibles_sans_session_ouverte()
    {
        SessionUtilisateur.Fermer();
        var (shell, fenetre) = CreerShell();
        try
        {
            Assert.True(AItem(shell, "finances"));
            Assert.True(AItem(shell, "utilisateurs"));
        }
        finally
        {
            fenetre.Close();
        }
    }

    // Copié tel quel de RolePermissionConfiguration.cs (PermissionsComptable), PLUS
    // AppareilConsulter : les 4 rôles non-admin l'ont tous via PermissionsSocleSynchronisation
    // (socle de synchro, sans rapport avec ce sous-projet) — l'inclure ici rend ce test capable
    // de détecter une régression qui réintroduirait AppareilConsulter dans une garde de ce
    // sous-projet (c'est exactement le bug corrigé aux tâches 7/9, voir progress.md).
    private static readonly string[] PermissionsComptable =
    [
        CodesPermission.PaiementConsulter, CodesPermission.DepenseConsulter,
        CodesPermission.TypeFraisConsulter, CodesPermission.PeriodeFraisConsulter, CodesPermission.GrilleTarifaireConsulter,
        CodesPermission.AppareilConsulter,
    ];

    private static readonly string[] PermissionsSecretariat =
    [
        CodesPermission.AnneeScolaireConsulter, CodesPermission.PeriodeNotationConsulter,
        CodesPermission.AppareilConsulter,
    ];

    // PeriodeNotationConsulter est aussi accordé à Enseignant (sans rapport avec ce sous-projet) ;
    // l'inclure ici détecte une régression qui réintroduirait ce code dans la garde Académique
    // (bug corrigé à la tâche 8/9).
    private static readonly string[] PermissionsEnseignant =
    [
        CodesPermission.PeriodeNotationConsulter, CodesPermission.AppareilConsulter,
    ];

    private static readonly string[] PermissionsVieScolaire =
    [
        CodesPermission.AppareilConsulter,
    ];

    [AvaloniaTheory]
    [InlineData("Enseignant")]
    [InlineData("Secretariat")]
    [InlineData("Comptable")]
    [InlineData("VieScolaire")]
    public void La_table_de_visibilite_du_sous_projet_1_est_respectee(string role)
    {
        var permissions = role switch
        {
            "Secretariat" => PermissionsSecretariat,
            "Comptable" => PermissionsComptable,
            "Enseignant" => PermissionsEnseignant,
            "VieScolaire" => PermissionsVieScolaire,
            _ => throw new ArgumentOutOfRangeException(nameof(role)),
        };
        SessionUtilisateur.Ouvrir("jeton", Guid.NewGuid(), role, permissions);
        var (shell, fenetre) = CreerShell();
        try
        {
            Assert.Equal(role == "Comptable", AItem(shell, "finances"));
            Assert.False(AItem(shell, "utilisateurs"));
        }
        finally
        {
            SessionUtilisateur.Fermer();
            fenetre.Close();
        }
    }
}
