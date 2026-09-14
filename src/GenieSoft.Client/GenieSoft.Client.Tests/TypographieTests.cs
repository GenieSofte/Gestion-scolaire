using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Xunit;

namespace GenieSoft.Client.Tests;

public class TypographieTests
{
    private static object Ressource(string cle)
    {
        Assert.True(Application.Current!.TryFindResource(cle, out var valeur),
            $"Ressource introuvable : {cle}");
        return valeur!;
    }

    [AvaloniaFact]
    public void LaPolicePublicSansEstReellementChargee()
    {
        var famille = Assert.IsType<FontFamily>(Ressource("FontUi"));

        // Si l'OTF n'est pas lisible par Avalonia, le gestionnaire de polices
        // retombe silencieusement sur la police par défaut — c'est exactement
        // ce que ce test doit attraper.
        var trouvee = FontManager.Current.TryGetGlyphTypeface(
            new Typeface(famille, FontStyle.Normal, FontWeight.Normal),
            out var glyphes);

        Assert.True(trouvee, "Aucun glyphe résolu pour Public Sans.");
        Assert.Equal("Public Sans", glyphes!.FamilyName);
    }

    [AvaloniaFact]
    public void LesQuatreGraissesSontDistinctes()
    {
        var famille = Assert.IsType<FontFamily>(Ressource("FontUi"));
        FontWeight[] graisses =
        [
            FontWeight.Normal, FontWeight.Medium, FontWeight.SemiBold, FontWeight.Bold,
        ];

        foreach (var graisse in graisses)
        {
            var trouvee = FontManager.Current.TryGetGlyphTypeface(
                new Typeface(famille, FontStyle.Normal, graisse), out var glyphes);
            Assert.True(trouvee, $"Graisse non résolue : {graisse}");
            Assert.Equal("Public Sans", glyphes!.FamilyName);

            // FamilyName seul ne prouve pas la distinction : les 4 demandes
            // pourraient toutes résoudre vers le même fichier (un gras
            // synthétisé depuis le Regular, par exemple) sans que ce test
            // ne le détecte. On vérifie donc aussi que le glyphe résolu
            // porte bien la graisse demandée.
            Assert.Equal(graisse, glyphes.Weight);
        }
    }

    [AvaloniaTheory]
    [InlineData("TextXs", 12.0)]
    [InlineData("LeadingXs", 16.0)]
    [InlineData("TextSm", 13.0)]
    [InlineData("LeadingSm", 20.0)]
    [InlineData("TextBase", 14.0)]
    [InlineData("LeadingBase", 21.0)]
    [InlineData("TextMd", 16.0)]
    [InlineData("LeadingMd", 24.0)]
    [InlineData("TextLg", 18.0)]
    [InlineData("LeadingLg", 26.0)]
    [InlineData("TextXl", 21.0)]
    [InlineData("LeadingXl", 28.0)]
    [InlineData("Text2Xl", 26.0)]
    [InlineData("Leading2Xl", 32.0)]
    [InlineData("Text3Xl", 32.0)]
    [InlineData("Leading3Xl", 40.0)]
    public void LEchelleTypographiqueCorrespondAuCss(string cle, double attendu)
    {
        Assert.Equal(attendu, Assert.IsType<double>(Ressource(cle)));
    }
}
