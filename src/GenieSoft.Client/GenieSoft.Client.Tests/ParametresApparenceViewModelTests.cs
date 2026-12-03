using System;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Parametres;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Couvre ParametresApparenceViewModel, extrait de ParametresViewModel le
/// 2026-09-28 (découpage progressif, voir RAPPORT.md) — mêmes cas que
/// l'ancien ParametresViewModelTests, ViewModel testé directement plutôt
/// qu'à travers la coquille. Collection séquentielle : ce ViewModel délègue
/// désormais à ServiceTheme (RAPPORT.md), un état statique partagé avec les
/// tests d'AppShell et de ServiceTheme lui-même.
/// </summary>
[Collection("État applicatif statique séquentiel")]
public class ParametresApparenceViewModelTests
{
    [Fact]
    public void SelectionnerThemeSombre_met_a_jour_les_proprietes_derivees()
    {
        var vm = new ParametresApparenceViewModel();

        try
        {
            vm.SelectionnerThemeSombreCommand.Execute(null);

            Assert.True(vm.ThemeEstSombre);
            Assert.False(vm.ThemeEstClair);
            Assert.False(vm.ThemeEstSysteme);
        }
        finally
        {
            ServiceTheme.Definir("system");
        }
    }

    // ---------- Travail 9b ----------

    private static double Luminance(string hex)
    {
        static double Canal(int v) { var c = v / 255.0; return c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4); }
        var h = hex.TrimStart('#');
        return 0.2126 * Canal(Convert.ToInt32(h[..2], 16)) + 0.7152 * Canal(Convert.ToInt32(h[2..4], 16)) + 0.0722 * Canal(Convert.ToInt32(h[4..6], 16));
    }

    private static double Contraste(string a, string b)
    {
        var (x, y) = (Luminance(a), Luminance(b));
        return (Math.Max(x, y) + 0.05) / (Math.Min(x, y) + 0.05);
    }

    [Fact]
    public void Travail9b_chaque_couleur_de_barre_garde_un_texte_lisible_AA()
    {
        foreach (var p in PaletteBarreLaterale.Toutes)
            foreach (var (encre, fond) in new[] { (p.Encre, p.Fond), (p.EncreAttenuee, p.Fond), (p.EncrePale, p.Fond), (p.EncrePale, p.Creux), (p.Encre, p.Actif), (p.EncreAttenuee, p.Actif) })
                Assert.True(Contraste(encre, fond) >= 4.5, $"{p.Nom} : {encre} sur {fond} = {Contraste(encre, fond):0.00}:1");
    }

    [Fact]
    public void Travail9b_bleu_nuit_par_defaut_et_une_cle_inconnue_y_retombe()
    {
        Assert.Equal("bleu-nuit", PaletteBarreLaterale.Toutes[0].Cle);
        Assert.Equal("bleu-nuit", PaletteBarreLaterale.Trouver("violet-fluo").Cle);
        Assert.Equal("Sauge", PaletteBarreLaterale.Trouver("sauge").Nom);
    }
}
