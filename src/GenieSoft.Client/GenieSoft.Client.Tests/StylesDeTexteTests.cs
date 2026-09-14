using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Xunit;

namespace GenieSoft.Client.Tests;

public class StylesDeTexteTests
{
    private static TextBlock TexteAvecClasse(string classe)
    {
        var bloc = new TextBlock { Text = "Aminata Souleymane", Classes = { classe } };
        var fenetre = new Window { Width = 400, Height = 100, Content = bloc };
        fenetre.Show();
        fenetre.Measure(new Size(400, 100));
        fenetre.Arrange(new Rect(0, 0, 400, 100));
        return bloc;
    }

    // Valeurs relevées dans PLAN/prototype/design-system.css, section 2.
    [AvaloniaTheory]
    [InlineData("page-title", 21d, 28d)]
    [InlineData("section-title", 18d, 26d)]
    [InlineData("card-title", 16d, 24d)]
    [InlineData("body", 14d, 21d)]
    [InlineData("small", 13d, 20d)]
    [InlineData("xs", 12d, 16d)]
    [InlineData("stat", 26d, 32d)]
    public void ChaqueStyleDeTexteAppliqueSaTailleEtSonInterligne(
        string classe, double tailleAttendue, double interligneAttendu)
    {
        var bloc = TexteAvecClasse(classe);
        Assert.Equal(tailleAttendue, bloc.FontSize);
        Assert.Equal(interligneAttendu, bloc.LineHeight);
    }

    [AvaloniaTheory]
    [InlineData("page-title")]
    [InlineData("section-title")]
    [InlineData("card-title")]
    [InlineData("stat")]
    public void LesTitresSontEnSemiBold(string classe)
    {
        Assert.Equal(FontWeight.SemiBold, TexteAvecClasse(classe).FontWeight);
    }

    // .text-small, .text-xs et .text-muted posent tous --ink-muted ;
    // .text-faint pose --ink-faint. Ce sont les seules classes de la section 2
    // qui touchent à la couleur.
    [AvaloniaTheory]
    [InlineData("small", "InkMutedBrush")]
    [InlineData("xs", "InkMutedBrush")]
    [InlineData("muted", "InkMutedBrush")]
    [InlineData("faint", "InkFaintBrush")]
    public void LesClassesDeCouleurPosentLeBonPinceau(string classe, string cleAttendue)
    {
        var bloc = TexteAvecClasse(classe);

        Assert.True(
            Application.Current!.TryGetResource(
                cleAttendue, Application.Current.ActualThemeVariant, out var valeur),
            $"Ressource introuvable : {cleAttendue}");
        var attendu = Assert.IsType<ISolidColorBrush>(valeur, exactMatch: false);
        var obtenu = Assert.IsType<ISolidColorBrush>(bloc.Foreground, exactMatch: false);

        Assert.Equal(attendu.Color, obtenu.Color);
    }

    // .text-body et les classes de couleur ne touchent pas à la graisse : un
    // TextBlock qui les porte garde celle de son contexte. Sans ce test, un
    // Setter de graisse posé par erreur passerait inaperçu.
    [AvaloniaTheory]
    [InlineData("body")]
    [InlineData("muted")]
    [InlineData("faint")]
    public void LesClassesSansGraisseNeLaTouchentPas(string classe)
    {
        Assert.Equal(FontWeight.Normal, TexteAvecClasse(classe).FontWeight);
    }
}
