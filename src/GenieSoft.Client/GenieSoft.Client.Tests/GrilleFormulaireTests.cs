using System.Linq;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using GenieSoft.Client.Controls;
using Xunit;

namespace GenieSoft.Client.Tests;

public class GrilleFormulaireTests
{
    [Theory]
    [InlineData(0, 2, 1)]
    [InlineData(300, 2, 1)]
    [InlineData(640, 2, 2)]
    [InlineData(900, 2, 2)]
    [InlineData(900, 4, 3)]
    [InlineData(1400, 4, 4)]
    [InlineData(5000, 4, 4)]
    public void CalculerColonnesRespecteLaLargeurEtLePlafond(double largeur, int colonnesMax, int colonnesAttendues)
    {
        Assert.Equal(colonnesAttendues, GrilleFormulaire.CalculerColonnes(largeur, colonnesMax));
    }

    /// <summary>Couvre le bug corrigé le 2026-09-21 (remonté par
    /// l'utilisateur, onglet Identité de Paramètres) : un enfant
    /// ColumnSpan=2 (champ "field-full", ex. Cycles proposés) au milieu du
    /// flux ne doit plus décaler ni écraser les enfants suivants — il doit
    /// sauter à sa propre rangée pleine largeur.</summary>
    [AvaloniaFact]
    public void AppliquerColonnesSauteALaRangeeSuivanteQuandUnEnfantNeTientPasDansLaCelluleCourante()
    {
        var champs = Enumerable.Range(0, 3).Select(_ => new Border { Width = 10, Height = 10 }).ToArray();
        var pleineLargeur = new Border { Width = 10, Height = 10 };
        Grid.SetColumnSpan(pleineLargeur, 2);
        var dernier = new Border { Width = 10, Height = 10 };

        var grille = new Grid();
        foreach (var champ in champs)
        {
            grille.Children.Add(champ);
        }

        grille.Children.Add(pleineLargeur);
        grille.Children.Add(dernier);

        GrilleFormulaire.SetEstActif(grille, true);

        var fenetre = new Window { Width = 900, Height = 600, Content = grille };
        fenetre.Show();

        Assert.Equal((0, 0), (Grid.GetColumn(champs[0]), Grid.GetRow(champs[0])));
        Assert.Equal((1, 0), (Grid.GetColumn(champs[1]), Grid.GetRow(champs[1])));
        Assert.Equal((0, 1), (Grid.GetColumn(champs[2]), Grid.GetRow(champs[2])));

        // Ne tient pas dans la cellule restante de la rangée 1 (colonne 1,
        // span 2) -> saute à sa propre rangée, pleine largeur.
        Assert.Equal((0, 2), (Grid.GetColumn(pleineLargeur), Grid.GetRow(pleineLargeur)));
        Assert.Equal(2, Grid.GetColumnSpan(pleineLargeur));

        // L'enfant suivant reprend après la rangée pleine largeur, PAS
        // comprimé à côté d'elle (c'était le bug : il atterrissait dans la
        // même rangée que "champs[2]", à mi-largeur).
        Assert.Equal((0, 3), (Grid.GetColumn(dernier), Grid.GetRow(dernier)));

        Assert.Equal(4, grille.RowDefinitions.Count);
    }
}
