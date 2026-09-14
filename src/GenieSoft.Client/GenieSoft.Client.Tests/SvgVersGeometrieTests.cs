using GenieSoft.IconGen;
using Xunit;

namespace GenieSoft.Client.Tests;

public class SvgVersGeometrieTests
{
    [Fact]
    public void UneLigneDevientUnSegment()
    {
        // <line x1="12" y1="9.5" x2="12" y2="14"/> de i-alert-triangle
        Assert.Equal("M12,9.5 L12,14", SvgVersGeometrie.Ligne(12, 9.5, 12, 14));
    }

    [Fact]
    public void UnCercleDevientDeuxDemiArcs()
    {
        // <circle cx="12" cy="12" r="9"/> de i-alert-circle
        Assert.Equal("M3,12 A9,9 0 1 0 21,12 A9,9 0 1 0 3,12 Z",
            SvgVersGeometrie.Cercle(12, 12, 9));
    }

    [Fact]
    public void UneEllipseUtiliseSesDeuxRayons()
    {
        Assert.Equal("M4,12 A8,5 0 1 0 20,12 A8,5 0 1 0 4,12 Z",
            SvgVersGeometrie.Ellipse(12, 12, 8, 5));
    }

    [Fact]
    public void UnRectangleSansRayonEstUnCheminDroit()
    {
        // <rect x="3" y="3" width="8" height="8"/> — cas sans rx
        Assert.Equal("M3,3 H11 V11 H3 Z", SvgVersGeometrie.Rectangle(3, 3, 8, 8, 0));
    }

    [Fact]
    public void UnRectangleArrondiPoseQuatreArcs()
    {
        // <rect x="3" y="3" width="8" height="8" rx="1.5"/> de i-dashboard
        Assert.Equal(
            "M4.5,3 H9.5 A1.5,1.5 0 0 1 11,4.5 V9.5 A1.5,1.5 0 0 1 9.5,11 " +
            "H4.5 A1.5,1.5 0 0 1 3,9.5 V4.5 A1.5,1.5 0 0 1 4.5,3 Z",
            SvgVersGeometrie.Rectangle(3, 3, 8, 8, 1.5));
    }

    [Fact]
    public void UnePolyligneNEstPasFermee()
    {
        // <path d="M17 14.5l1.6 1.6L22 12.5"/> exprimé en polyline
        Assert.Equal("M17,14.5 L18.6,16.1 L22,12.5",
            SvgVersGeometrie.Points("17,14.5 18.6,16.1 22,12.5", ferme: false));
    }

    [Fact]
    public void UnPolygoneEstFerme()
    {
        // <polygon points="12,3 21,8 12,13 3,8"/> de i-layers
        Assert.Equal("M12,3 L21,8 L12,13 L3,8 Z",
            SvgVersGeometrie.Points("12,3 21,8 12,13 3,8", ferme: true));
    }

    [Fact]
    public void LesPointsAcceptentLesEspacesCommeSeparateurs()
    {
        // SVG autorise "12 3 21 8" autant que "12,3 21,8"
        Assert.Equal("M12,3 L21,8", SvgVersGeometrie.Points("12 3 21 8", ferme: false));
    }

    [Theory]
    [InlineData(12.0, "12")]
    [InlineData(9.5, "9.5")]
    [InlineData(19.3, "19.3")]
    [InlineData(1.25, "1.25")]
    public void LesNombresSontEcritsEnCultureInvariante(double valeur, string attendu)
    {
        // Sur une machine en locale française, 9.5 s'écrirait "9,5" et casserait
        // l'analyse du chemin par Avalonia.
        Assert.Equal(attendu, SvgVersGeometrie.Nombre(valeur));
    }
}
