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
}
