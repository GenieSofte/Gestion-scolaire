using Avalonia.Styling;
using Avalonia.Media;
using Avalonia.Headless.XUnit;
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

    // ---------- Travail 12 ----------

    [Fact]
    public void Travail12_l_accent_de_chaque_couleur_reste_lisible_AA_en_clair_et_en_sombre()
    {
        foreach (var p in PaletteBarreLaterale.Toutes)
        {
            // Clair : accent sur papier et surface, texte papier sur bouton accent. Sombre : accent sur papier sombre, texte sombre sur bouton.
            foreach (var (a, b, quoi) in new[] {
                (p.Clair.Principal, "#FBFAF7", "accent clair / papier"), (p.Clair.Principal, "#FFFFFF", "accent clair / surface"),
                (p.Clair.Fonce, p.Clair.Pale, "accent foncé / pâle"),
                (p.Sombre.Principal, "#12211B", "accent sombre / papier"), (p.Sombre.Fonce, p.Sombre.Pale, "accent sombre foncé / pâle") })
                Assert.True(Contraste(a, b) >= 4.5, $"{p.Nom} {quoi} : {a} sur {b} = {Contraste(a, b):0.00}:1");
        }
    }

    [AvaloniaFact]
    public void Travail12_choisir_une_couleur_recolore_les_boutons_et_garde_le_vert_reussi()
    {
        var app = Avalonia.Application.Current!;
        try
        {
            foreach (var p in PaletteBarreLaterale.Toutes)
            {
                PaletteBarreLaterale.Definir(p.Cle);
                foreach (var (v, accent) in new[] { (ThemeVariant.Light, p.Clair), (ThemeVariant.Dark, p.Sombre) })
                {
                    Assert.True(app.TryGetResource("Sage600Brush", v, out var r));
                    Assert.Equal(Color.Parse(accent.Principal), ((ISolidColorBrush)r!).Color);
                    Assert.True(app.TryGetResource("SuccessBrush", v, out var s));
                    Assert.Equal(Color.Parse(v == ThemeVariant.Light ? "#2D6A4F" : "#8FBFA8"), ((ISolidColorBrush)s!).Color);
                }
            }
        }
        finally
        {
            PaletteBarreLaterale.Definir(PaletteBarreLaterale.ParDefaut);
        }
    }
}
