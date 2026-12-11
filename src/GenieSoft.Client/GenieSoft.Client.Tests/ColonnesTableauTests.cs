using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Avalonia.Controls;
using GenieSoft.Client.Controls;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>RAPPORT.md §157 : colonnes des tableaux de Finances.</summary>
public class ColonnesTableauTests
{
    // Chemin du source, pas du dossier de compilation : les tests compilés ailleurs (--artifacts-path) trouvent toujours la vue.
    private static string DossierSource([CallerFilePath] string chemin = "") => Path.GetDirectoryName(chemin)!;

    [Fact]
    public void Lire_comprend_fixe_elastique_minimum_et_auto()
    {
        Assert.Equal(new GridLength(120), ColonnesTableau.Lire("120").Width);
        var etoile = ColonnesTableau.Lire("*200");
        Assert.True(etoile.Width.IsStar);
        Assert.Equal(200, etoile.MinWidth);
        Assert.True(ColonnesTableau.Lire("Auto").Width.IsAuto);
    }

    /// <summary>Chaque tableau : une seule colonne élastique, et l'en-tête comme les lignes lisent la même définition.</summary>
    [Fact]
    public void Chaque_tableau_de_Finances_a_une_seule_colonne_elastique_partagee_par_en_tete_et_lignes()
    {
        var vue = File.ReadAllText(Path.Combine(DossierSource(), "../GenieSoft.Client/Views/Finances/FinancesView.axaml"));
        foreach (var cle in new[] { "ColonnesPaiements", "ColonnesDepenses", "ColonnesSalaires" })
        {
            var definition = Regex.Match(vue, $"<x:String x:Key=\"{cle}\">([^<]+)</x:String>").Groups[1].Value;
            Assert.Equal(1, definition.Split(',').Count(c => c.Trim().StartsWith('*')));
            Assert.Equal(2, Regex.Matches(vue, $"ColonnesTableau.Definition=\"{{StaticResource {cle}}}\"").Count);
        }

        Assert.DoesNotContain("HorizontalScrollBarVisibility=\"Auto\"", vue); // la largeur infinie décalait les colonnes
    }
}
