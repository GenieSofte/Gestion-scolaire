using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Xunit;

namespace GenieSoft.Client.Tests;

public class IconesTests
{
    /// <summary>Les 57 clés d'icône attendues, dans l'ordre de PLAN/prototype/icons.svg.</summary>
    public static readonly string[] Cles =
    [
        "IconDashboard", "IconUsers", "IconUserCheck", "IconLayers", "IconBook",
        "IconEdit", "IconAttendance", "IconWallet", "IconSliders", "IconFileText",
        "IconBarChart", "IconLogOut", "IconSearch", "IconFilter", "IconSort",
        "IconChevronDown", "IconChevronRight", "IconChevronLeft", "IconChevronUp",
        "IconX", "IconCheck", "IconPlus", "IconMore", "IconTrash", "IconDownload",
        "IconUpload", "IconEye", "IconEyeOff", "IconPrinter", "IconQrcode",
        "IconBell", "IconWifi", "IconWifiOff", "IconSync", "IconCloudCheck",
        "IconAlertTriangle", "IconAlertCircle", "IconInfo", "IconMoon", "IconSun",
        "IconLock", "IconMail", "IconPhone", "IconMapPin", "IconIdCard",
        "IconArrowLeft", "IconArrowRight", "IconCalendar", "IconClock",
        "IconUserCircle", "IconGrip", "IconInbox", "IconServerOff", "IconBuilding",
        "IconGlobe", "IconHome", "IconMessage",
    ];

    /// <summary>Les 6 clés de géométrie pleine (fill="currentColor").</summary>
    public static readonly string[] ClesPleines =
    [
        "IconWifiSolid", "IconWifiOffSolid", "IconAlertTriangleSolid",
        "IconAlertCircleSolid", "IconInfoSolid", "IconServerOffSolid",
    ];

    /// <summary>Marge accordée à la tessellation des arcs : Bounds est calculé
    /// sur la polyligne d'approximation d'Avalonia, dont l'écart mesuré au
    /// cercle exact ne dépasse pas 0,003 unité (revue de branche). 0,01 laisse
    /// donc passer la tessellation et rien d'autre : l'écart d'IconBell avant
    /// correction était de 6,3 unités.</summary>
    private const double Tolerance = 0.01;

    private static StreamGeometry Geometrie(string cle)
    {
        Assert.True(Application.Current!.TryFindResource(cle, out var valeur),
            $"Géométrie d'icône introuvable : {cle}");
        return Assert.IsType<StreamGeometry>(valeur);
    }

    [AvaloniaFact]
    public void LesCinquanteSeptIconesSontPresentes()
    {
        Assert.Equal(57, Cles.Length);
        foreach (var cle in Cles)
        {
            var bornes = Geometrie(cle).Bounds;
            Assert.True(bornes.Width > 0 && bornes.Height > 0, $"Géométrie vide : {cle}");
        }
    }

    [AvaloniaFact]
    public void LesIconesAElementsPleinsOntLeurGeometrieSeparee()
    {
        // 5 icônes portent un point plein (fill="currentColor" stroke="none")
        // et i-server-off deux points obtenus par des traits de longueur nulle.
        Assert.Equal(6, ClesPleines.Length);
        foreach (var cle in ClesPleines)
        {
            var bornes = Geometrie(cle).Bounds;
            Assert.True(bornes.Width > 0 && bornes.Height > 0, $"Géométrie pleine vide : {cle}");
        }
    }

    [AvaloniaFact]
    public void ChaqueGeometrieTientDansLaZoneDeDessinDeVingtQuatre()
    {
        // Toutes les icônes ont viewBox="0 0 24 24" : rien ne doit en sortir,
        // sinon la mise à l'échelle par le contrôle Icon serait fausse.
        //
        // La boucle porte sur les 57 clés de trait ET sur les 6 clés Solid :
        // une seule clé sondée ne prouve rien de la famille, et c'est
        // précisément ce trou qui a laissé passer IconBell (X = −1,799,
        // produit par un S SVG mal réinterprété par Avalonia).
        foreach (var cle in Cles.Concat(ClesPleines))
        {
            var bornes = Geometrie(cle).Bounds;
            Assert.True(bornes.X >= -Tolerance && bornes.Y >= -Tolerance,
                $"{cle} sort de la zone 24×24 par le haut ou la gauche : {bornes}.");
            Assert.True(bornes.Right <= 24 + Tolerance && bornes.Bottom <= 24 + Tolerance,
                $"{cle} sort de la zone 24×24 par le bas ou la droite : {bornes}.");
        }
    }
}
