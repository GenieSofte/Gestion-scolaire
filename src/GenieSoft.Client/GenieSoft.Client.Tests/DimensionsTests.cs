using Avalonia;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Xunit;

namespace GenieSoft.Client.Tests;

public class DimensionsTests
{
    private static object Ressource(string cle)
    {
        Assert.True(Application.Current!.TryFindResource(cle, out var valeur),
            $"Ressource introuvable : {cle}");
        return valeur!;
    }

    // tokens.css — grille d'espacement 4px stricte. Le nom garde l'indice CSS :
    // Space6 vaut 24 parce que --space-6 vaut 24px.
    [AvaloniaTheory]
    [InlineData("Space1", 4.0)]
    [InlineData("Space2", 8.0)]
    [InlineData("Space3", 12.0)]
    [InlineData("Space4", 16.0)]
    [InlineData("Space5", 20.0)]
    [InlineData("Space6", 24.0)]
    [InlineData("Space8", 32.0)]
    [InlineData("Space12", 48.0)]
    [InlineData("Space16", 64.0)]
    [InlineData("Space24", 96.0)]
    [InlineData("RowHeightComfortable", 48.0)]
    [InlineData("RowHeightCompact", 36.0)]
    [InlineData("RowHeightHeader", 40.0)]
    [InlineData("TapTarget", 44.0)]
    [InlineData("ControlH", 38.0)]
    [InlineData("ControlHSm", 32.0)]
    [InlineData("IconXs", 14.0)]
    [InlineData("IconSm", 16.0)]
    [InlineData("IconMd", 20.0)]
    [InlineData("IconLg", 24.0)]
    [InlineData("Icon2Xl", 48.0)]
    [InlineData("AvatarSm", 24.0)]
    [InlineData("AvatarMd", 32.0)]
    [InlineData("AvatarLg", 56.0)]
    [InlineData("Avatar2Xl", 96.0)]
    [InlineData("SidebarW", 200.0)]
    [InlineData("SidebarWCollapsed", 72.0)]
    [InlineData("BrandMark", 32.0)]
    [InlineData("SwitchW", 40.0)]
    [InlineData("SwitchH", 24.0)]
    [InlineData("SwitchThumb", 18.0)]
    [InlineData("CheckboxSize", 18.0)]
    [InlineData("ContentMax", 1280.0)]
    [InlineData("SearchFieldW", 280.0)]
    [InlineData("ToastW", 340.0)]
    [InlineData("EmptyMax", 360.0)]
    [InlineData("FormW", 360.0)]
    [InlineData("ModalW", 480.0)]
    [InlineData("ModalWLg", 640.0)]
    [InlineData("DropdownWMin", 200.0)]
    [InlineData("PaletteW", 560.0)]
    [InlineData("PaletteListMaxH", 360.0)]
    [InlineData("TableMinW", 720.0)]
    [InlineData("DonutSize", 120.0)]
    [InlineData("DonutStrokeW", 14.0)]
    [InlineData("SettingsNavW", 220.0)]
    [InlineData("ParamInputW", 160.0)]
    [InlineData("ThemePreviewW", 88.0)]
    [InlineData("ThemePreviewH", 60.0)]
    [InlineData("SkelBtnW", 96.0)]
    public void LesDimensionsCorrespondentAuCss(string cle, double attendu)
    {
        Assert.Equal(attendu, Assert.IsType<double>(Ressource(cle)));
    }

    [AvaloniaTheory]
    [InlineData("RadiusXs", 4.0)]
    [InlineData("RadiusControl", 6.0)]
    [InlineData("RadiusCard", 10.0)]
    [InlineData("RadiusFloat", 16.0)]
    [InlineData("RadiusPill", 999.0)]
    public void LesRayonsSontDifferenciesParHierarchie(string cle, double attendu)
    {
        var rayon = Assert.IsType<CornerRadius>(Ressource(cle));
        Assert.Equal(attendu, rayon.TopLeft);
        Assert.Equal(attendu, rayon.BottomRight);
    }

    [AvaloniaTheory]
    [InlineData("DurationFast", 120)]
    [InlineData("DurationBase", 180)]
    [InlineData("DurationSlow", 220)]
    public void LesDureesCorrespondentAuCss(string cle, int millisecondesAttendues)
    {
        var duree = Assert.IsType<TimeSpan>(Ressource(cle));
        Assert.Equal(millisecondesAttendues, (int)duree.TotalMilliseconds);
    }

    [AvaloniaFact]
    public void LaCourbeEstCelleDuCss()
    {
        // cubic-bezier(0.16, 1, 0.3, 1)
        var courbe = Assert.IsType<SplineEasing>(Ressource("EaseStandard"));
        Assert.Equal(0.16, courbe.X1, 4);
        Assert.Equal(1.0, courbe.Y1, 4);
        Assert.Equal(0.3, courbe.X2, 4);
        Assert.Equal(1.0, courbe.Y2, 4);
    }
}
