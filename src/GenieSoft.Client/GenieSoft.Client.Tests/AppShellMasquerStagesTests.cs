using System;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using GenieSoft.Client.Controls;
using GenieSoft.Client.Tests.Services;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Couvre <see cref="AppShell"/> : l'item "Stages" de la sidebar
/// (avis de l'utilisateur, 2026-10-10) ne doit plus rester systématiquement
/// visible pour un établissement qui n'a jamais activé le type
/// d'enseignement Professionnel. Un identifiant d'établissement fraîchement
/// généré n'a par construction AUCUNE ligne EtablissementTypeEnseignementActif
/// dans la vraie base locale (jamais écrit nulle part) : le cas "Professionnel
/// inactif" se vérifie donc en lecture seule, sans polluer la base locale
/// partagée entre les tests — voir le commentaire de tête d'
/// AppShellBadgeUtilisateurTests pour la raison de la collection
/// séquentielle (ConfigurationClient est un singleton statique partagé par
/// tout le processus de test).</summary>
[Collection("État applicatif statique séquentiel")]
public class AppShellMasquerStagesTests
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

    private static async Task AttendreAsync(Func<bool> condition)
    {
        for (var i = 0; i < 200 && !condition(); i++) await Task.Delay(10);
    }

    [AvaloniaFact]
    public async Task LItem_stages_disparait_pour_un_etablissement_qui_na_jamais_active_le_professionnel()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        var (shell, fenetre) = CreerShell();
        try
        {
            await AttendreAsync(() => !shell.NavGroups.SelectMany(g => g.Elements).Any(e => e.Cle == "stages"));

            Assert.DoesNotContain(shell.NavGroups.SelectMany(g => g.Elements), e => e.Cle == "stages");
            // Les items voisins du même groupe ("Pédagogie") restent intacts —
            // seul "stages" est retiré, jamais le groupe entier.
            Assert.Contains(shell.NavGroups.SelectMany(g => g.Elements), e => e.Cle == "eleves");
            Assert.Contains(shell.NavGroups.SelectMany(g => g.Elements), e => e.Cle == "matieres");
        }
        finally
        {
            fenetre.Close();
        }
    }
}
