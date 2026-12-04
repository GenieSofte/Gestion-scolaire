using Avalonia;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Styling;
using Xunit;

namespace GenieSoft.Client.Tests;

public class ThemeTests
{
    private static Color CouleurDe(string cle, ThemeVariant variante)
    {
        var trouvee = Application.Current!.TryGetResource(cle, variante, out var valeur);
        Assert.True(trouvee, $"Ressource introuvable en {variante} : {cle}");
        // Le compilateur XAML d'Avalonia 12.1.2 optimise tout SolidColorBrush
        // à couleur statique en ImmutableSolidColorBrush à la compilation
        // (constaté via Avalonia.Build.Tasks.dll). La ressource se résout
        // bien et porte la bonne couleur — seul le type concret change, d'où
        // l'interface ISolidColorBrush plutôt que la classe SolidColorBrush.
        var pinceau = Assert.IsType<ISolidColorBrush>(valeur, exactMatch: false);
        return pinceau.Color;
    }

    private static BoxShadow OmbreDe(string cle, ThemeVariant variante)
    {
        var trouvee = Application.Current!.TryGetResource(cle, variante, out var valeur);
        Assert.True(trouvee, $"Ressource introuvable en {variante} : {cle}");
        var ombres = Assert.IsType<BoxShadows>(valeur);
        // tokens.css : « Ombre unique (jamais multi-couche) ».
        Assert.Equal(1, ombres.Count);
        return ombres[0];
    }

    // Valeurs relevées dans PLAN/prototype/tokens.css, bloc :root
    [AvaloniaTheory]
    [InlineData("PaperBrush", "#FBFAF7")]
    [InlineData("SurfaceBrush", "#FFFFFF")]
    [InlineData("SurfaceSunkenBrush", "#F4F2EC")]
    [InlineData("SurfaceRaisedBrush", "#FFFFFF")]
    [InlineData("InkBrush", "#12211B")]
    [InlineData("InkMutedBrush", "#5A6B62")]
    [InlineData("InkFaintBrush", "#66756C")]
    [InlineData("LineBrush", "#E5E2D9")]
    [InlineData("LineStrongBrush", "#928869")]
    [InlineData("HoneyBrush", "#E9C46A")]
    [InlineData("HoneyInkBrush", "#5C4415")]
    [InlineData("HoneyTintBrush", "#FBF3E0")]
    [InlineData("DangerBrush", "#9B2C2C")]
    [InlineData("DangerInkBrush", "#9B2C2C")]
    [InlineData("DangerTintBrush", "#F7E9E9")]
    [InlineData("WarnBrush", "#8A5A2B")]
    [InlineData("WarnTintBrush", "#F5EBDF")]
    [InlineData("InfoBrush", "#2B5F8A")]
    [InlineData("InfoTintBrush", "#E8EFF5")]
    [InlineData("SuccessBrush", "#2D6A4F")]
    [InlineData("SuccessTintBrush", "#EAF2ED")]
    [InlineData("DisabledBgBrush", "#F4F2EC")]
    [InlineData("DisabledInkBrush", "#A9B3AC")]
    public void LeThemeClairCorrespondAuCss(string cle, string hexAttendu)
    {
        Assert.Equal(Color.Parse(hexAttendu), CouleurDe(cle, ThemeVariant.Light));
    }

    // Valeurs relevées dans tokens.css, bloc :root[data-theme="dark"]
    [AvaloniaTheory]
    [InlineData("PaperBrush", "#12211B")]
    [InlineData("SurfaceBrush", "#182A22")]
    [InlineData("SurfaceSunkenBrush", "#0E1A15")]
    [InlineData("SurfaceRaisedBrush", "#1F332A")]
    [InlineData("InkBrush", "#FBFAF7")]
    [InlineData("InkMutedBrush", "#9AA8A0")]
    [InlineData("InkFaintBrush", "#7D8C83")]
    [InlineData("LineBrush", "#2A3B32")]
    [InlineData("LineStrongBrush", "#61816F")]
    [InlineData("HoneyBrush", "#E9C46A")]
    [InlineData("HoneyInkBrush", "#FBF3E0")]
    [InlineData("HoneyTintBrush", "#3A2F16")]
    [InlineData("DangerBrush", "#E29797")]
    [InlineData("DangerInkBrush", "#E29797")]
    [InlineData("DangerTintBrush", "#3A2020")]
    [InlineData("WarnBrush", "#D8B27C")]
    [InlineData("WarnTintBrush", "#3A2E1A")]
    [InlineData("InfoBrush", "#8FB4D8")]
    [InlineData("InfoTintBrush", "#1C2C3A")]
    [InlineData("SuccessBrush", "#8FBFA8")]
    [InlineData("SuccessTintBrush", "#1E332A")]
    [InlineData("DisabledBgBrush", "#1A2921")]
    [InlineData("DisabledInkBrush", "#52605A")]
    public void LeThemeSombreCorrespondAuCss(string cle, string hexAttendu)
    {
        Assert.Equal(Color.Parse(hexAttendu), CouleurDe(cle, ThemeVariant.Dark));
    }

    [AvaloniaTheory]
    [InlineData("OverlayScrimBrush", "#5212211B", "#8C040A07")]
    public void LesScrimsPortentLeurAlpha(string cle, string clairAttendu, string sombreAttendu)
    {
        Assert.Equal(Color.Parse(clairAttendu), CouleurDe(cle, ThemeVariant.Light));
        Assert.Equal(Color.Parse(sombreAttendu), CouleurDe(cle, ThemeVariant.Dark));
    }

    // Valeurs relevées dans tokens.css, blocs :root et :root[data-theme="dark"].
    // L'alpha rgba() est converti en #AARRGGBB par round(alpha × 255), même
    // convention que les scrims de la tâche 3.
    [AvaloniaTheory]
    [InlineData("ShadowFloat", false, 8d, 24d, "#2412211B")]   // rgba(18,33,27,0.14)
    [InlineData("ShadowModal", false, 16d, 40d, "#3312211B")]  // rgba(18,33,27,0.20)
    [InlineData("ShadowFloat", true, 8d, 24d, "#73040A07")]    // rgba(4,10,7,0.45)
    [InlineData("ShadowModal", true, 16d, 40d, "#99040A07")]   // rgba(4,10,7,0.6)
    public void LesOmbresCorrespondentAuCss(
        string cle, bool sombre, double decalageY, double flou, string couleurAttendue)
    {
        var ombre = OmbreDe(cle, sombre ? ThemeVariant.Dark : ThemeVariant.Light);

        Assert.Equal(0d, ombre.OffsetX);
        Assert.Equal(decalageY, ombre.OffsetY);
        Assert.Equal(flou, ombre.Blur);
        Assert.Equal(0d, ombre.Spread);
        Assert.Equal(Color.Parse(couleurAttendue), ombre.Color);
        Assert.False(ombre.IsInset);
    }

    // Le thème sombre n'est pas une inversion : ses ombres sont plus opaques et
    // plus noires, pas les mêmes valeurs recopiées. Ce test attrape le
    // copier-coller d'un fichier de thème à l'autre.
    [AvaloniaFact]
    public void LesOmbresDiffererentEntreLesDeuxThemes()
    {
        Assert.NotEqual(OmbreDe("ShadowFloat", ThemeVariant.Light).Color,
                        OmbreDe("ShadowFloat", ThemeVariant.Dark).Color);
        Assert.NotEqual(OmbreDe("ShadowModal", ThemeVariant.Light).Color,
                        OmbreDe("ShadowModal", ThemeVariant.Dark).Color);
    }

    // tokens.css : ces quatre valeurs sont volontairement HORS du système
    // sémantique — un panneau de marque et les nuances du sélecteur de thème
    // ne s'inversent pas. Le bug de thème sombre de .auth-brand venait de là.
    [AvaloniaTheory]
    [InlineData("SwatchLightPaperBrush", "#FBFAF7")]
    [InlineData("SwatchLightSurfaceBrush", "#FFFFFF")]
    [InlineData("SwatchLightAccentBrush", "#2D6A4F")]
    [InlineData("SwatchDarkPaperBrush", "#12211B")]
    [InlineData("SwatchDarkSurfaceBrush", "#182A22")]
    [InlineData("SwatchDarkAccentBrush", "#8FBFA8")]
    public void LesValeursFigeesNeChangentPasAvecLeTheme(string cle, string hexAttendu)
    {
        var attendu = Color.Parse(hexAttendu);
        Assert.Equal(attendu, CouleurDe(cle, ThemeVariant.Light));
        Assert.Equal(attendu, CouleurDe(cle, ThemeVariant.Dark));
    }

    // Travail 9b : l'accent et le panneau de marque suivent la palette choisie (Paramètres > Apparence),
    // pas tokens.css ; la palette « sauge » redonne exactement les valeurs du CSS.
    [AvaloniaTheory]
    [InlineData("Sage600Brush")]
    [InlineData("Sage700Brush")]
    [InlineData("SageTintBrush")]
    [InlineData("SageTintStrongBrush")]
    [InlineData("FocusRingBrush")]
    [InlineData("SelectedBgBrush")]
    public void LAccentSuitLaPaletteChoisie(string cle)
    {
        var p = GenieSoft.Client.Services.PaletteBarreLaterale.Trouver(GenieSoft.Client.Services.PaletteBarreLaterale.Selectionnee);
        string Attendu(GenieSoft.Client.Services.Accent a) => cle switch
        {
            "Sage700Brush" => a.Fonce,
            "SageTintBrush" or "SelectedBgBrush" => a.Pale,
            "SageTintStrongBrush" => a.PaleFort,
            _ => a.Principal,
        };
        Assert.Equal(Color.Parse(Attendu(p.Clair)), CouleurDe(cle, ThemeVariant.Light));
        Assert.Equal(Color.Parse(Attendu(p.Sombre)), CouleurDe(cle, ThemeVariant.Dark));
    }

    [AvaloniaFact]
    public void LePanneauDeMarqueSuitLaPaletteSansDependreDuTheme()
    {
        var p = GenieSoft.Client.Services.PaletteBarreLaterale.Trouver(GenieSoft.Client.Services.PaletteBarreLaterale.Selectionnee);
        foreach (var v in new[] { ThemeVariant.Light, ThemeVariant.Dark })
        {
            Assert.Equal(Color.Parse(p.Fond), CouleurDe("AuthBrandBgBrush", v));
            Assert.Equal(Color.Parse(p.Encre), CouleurDe("AuthBrandFgBrush", v));
        }
    }

    [Fact]
    public void LaPaletteSaugeRedonneLesValeursDuCss()
    {
        var s = GenieSoft.Client.Services.PaletteBarreLaterale.Trouver("sauge");
        Assert.Equal(("#2D6A4F", "#1E4636", "#EAF2ED", "#D7E8DE"), (s.Clair.Principal, s.Clair.Fonce, s.Clair.Pale, s.Clair.PaleFort));
        Assert.Equal(("#8FBFA8", "#B7DBC7", "#1E332A", "#26402F"), (s.Sombre.Principal, s.Sombre.Fonce, s.Sombre.Pale, s.Sombre.PaleFort));
        Assert.Equal("#1E4636", s.Fond);
    }
}
