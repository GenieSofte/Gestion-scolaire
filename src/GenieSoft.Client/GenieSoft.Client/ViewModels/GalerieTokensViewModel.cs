using System.Collections.Generic;
using Avalonia;
using Avalonia.Styling;

namespace GenieSoft.Client.ViewModels;

/// <param name="Nom">Clé de la ressource, telle qu'employée en XAML.</param>
/// <param name="Description">Son rôle et, quand il existe, le ratio WCAG documenté
/// dans tokens.css pour le thème actuellement affiché. Douze pinceaux ont un
/// ratio qui diffère entre le bloc clair (:root) et le bloc sombre
/// (:root[data-theme="dark"]) — jusqu'à changer la mention AA/AAA — donc leur
/// texte dépend du thème passé au constructeur du ViewModel. Les ~26 autres
/// n'ont pas de ratio documenté et gardent une description unique.</param>
public sealed record EntreeToken(string Nom, string Description);

/// <summary>
/// Alimente l'écran de vérification visuelle du socle de tokens.
/// Les listes sont écrites en dur à dessein : cet écran doit échouer si une
/// ressource disparaît, pas s'adapter silencieusement.
/// </summary>
public sealed class GalerieTokensViewModel
{
    /// <summary>Suit le thème réellement actif de l'application au moment de la
    /// construction — pratique pour MainView, qui n'a pas de logique de thème
    /// à câbler elle-même.</summary>
    public GalerieTokensViewModel()
        : this(Application.Current?.ActualThemeVariant)
    {
    }

    /// <summary>Variante explicite — utilisée par les tests d'export, pour que
    /// le texte des ratios corresponde toujours exactement au thème réellement
    /// peint dans la fenêtre capturée, sans dépendre d'un état ambiant.</summary>
    public GalerieTokensViewModel(ThemeVariant? variante)
    {
        Couleurs = ConstruireCouleurs(sombre: variante == ThemeVariant.Dark);
    }

    public IReadOnlyList<EntreeToken> Couleurs { get; }

    // Les fragments de ratio ci-dessous sont recopiés caractère pour
    // caractère depuis PLAN/prototype/tokens.css (blocs :root et
    // :root[data-theme="dark"]) — jamais reformulés ni recalculés.
    private static IReadOnlyList<EntreeToken> ConstruireCouleurs(bool sombre) =>
    [
        new("PaperBrush", "Fond de page"),
        new("SurfaceBrush", "Surface : carte, champ"),
        new("SurfaceSunkenBrush", "Surface enfoncée"),
        new("SurfaceRaisedBrush", "Surface surélevée"),
        new("InkBrush", "Texte principal — 15.98:1 AAA"),
        new("InkMutedBrush", sombre
            ? "Texte atténué — 6.74:1 sur --paper — AAA"
            : "Texte atténué — 5.42:1 sur --paper — AA"),
        new("InkFaintBrush", sombre
            ? "4.73:1 sur --paper — AA (texte fin : libellés nav, horodatages, placeholders)"
            : "4.65:1 sur --paper — AA (texte fin : libellés nav, horodatages, placeholders)"),
        new("LineBrush", "Filet décoratif"),
        new("LineStrongBrush", sombre
            ? "Bordure de composant — 3.50:1 sur --surface — AA composant (bordures de champs)"
            : "Bordure de composant — 3.53:1 sur --surface — AA composant (bordures de champs)"),
        new("Sage600Brush", sombre
            ? "Primaire — 8.09:1 sur --paper — AAA"
            : "Primaire — 6.12:1 sur --paper — AA ; 6.12:1 pour --paper sur --sage-600 (texte de bouton primaire)"),
        new("Sage700Brush", "Primaire survol et appui"),
        new("SageTintBrush", "Fond pâle primaire"),
        new("SageTintStrongBrush", "Fond pâle primaire appuyé"),
        new("HoneyBrush", sombre
            ? "Accent secondaire — 9.98:1 sur --paper — AAA"
            : "Accent secondaire"),
        new("HoneyInkBrush", sombre
            ? "Texte sur fond miel — 11.89:1 sur --honey-tint — AAA"
            : "Texte sur fond miel — 8.29:1 sur --honey-tint — AAA"),
        new("HoneyTintBrush", "Fond pâle miel"),
        new("DangerBrush", sombre
            ? "Danger — 7.23:1 sur --paper — AAA ; 6.47:1 sur --danger-tint — AA"
            : "Danger — 7.21:1 sur --paper — AAA ; 6.37:1 sur --danger-tint — AA"),
        new("DangerInkBrush", "Texte de danger"),
        new("DangerTintBrush", "Fond pâle danger"),
        new("WarnBrush", sombre
            ? "Avertissement — 8.40:1 sur --paper — AAA ; 6.67:1 sur --warn-tint — AA"
            : "Avertissement — 5.62:1 sur --paper — AA ; 4.98:1 sur --warn-tint — AA"),
        new("WarnTintBrush", "Fond pâle avertissement"),
        new("InfoBrush", sombre
            ? "Information — 7.69:1 sur --paper — AAA ; 6.59:1 sur --info-tint — AA"
            : "Information — 6.48:1 sur --paper — AA ; 5.83:1 sur --info-tint — AA"),
        new("InfoTintBrush", "Fond pâle information"),
        new("SuccessBrush", sombre
            ? "Succès — = --sage-600 ; 6.52:1 sur --success-tint — AA"
            : "Succès — = --sage-600 ; 5.61:1 sur --success-tint — AA"),
        new("SuccessTintBrush", "Fond pâle succès"),
        new("FocusRingBrush", sombre
            ? "Anneau de focus — jamais supprimé ; 7.31:1 sur --surface, 8.09:1 sur --paper"
            : "Anneau de focus — jamais supprimé ; 6.39:1 sur --surface, 6.12:1 sur --paper — largement au-dessus du 3:1 requis"),
        new("SelectedBgBrush", "Fond de sélection"),
        new("DisabledBgBrush", "Fond désactivé"),
        new("DisabledInkBrush", sombre
            ? "Texte désactivé — 2.30:1 — sous AA, volontaire : WCAG 1.4.3 exempte le texte d'un composant désactivé"
            : "Texte désactivé — 1.93:1 — sous AA, volontaire : WCAG 1.4.3 exempte le texte d'un composant désactivé"),
        new("OverlayScrimBrush", "Voile des surfaces flottantes"),
        new("AuthBrandBgBrush", "Panneau de marque auth — figé, ne s'inverse pas"),
        new("AuthBrandFgBrush", "Texte du panneau de marque — figé"),
        new("SwatchLightPaperBrush", "Nuance du sélecteur de thème — figée"),
        new("SwatchLightSurfaceBrush", "Nuance du sélecteur de thème — figée"),
        new("SwatchLightAccentBrush", "Nuance du sélecteur de thème — figée"),
        new("SwatchDarkPaperBrush", "Nuance du sélecteur de thème — figée"),
        new("SwatchDarkSurfaceBrush", "Nuance du sélecteur de thème — figée"),
        new("SwatchDarkAccentBrush", "Nuance du sélecteur de thème — figée"),
    ];

    public IReadOnlyList<EntreeToken> Espacements { get; } =
    [
        new("Space1", "4 px"),
        new("Space2", "8 px"),
        new("Space3", "12 px"),
        new("Space4", "16 px"),
        new("Space5", "20 px"),
        new("Space6", "24 px"),
        new("Space8", "32 px"),
        new("Space12", "48 px"),
        new("Space16", "64 px"),
        new("Space24", "96 px"),
    ];

    /// <summary>Les 41 clés de Dimensions.axaml qui ne sont ni un pas
    /// d'espacement ni un rayon — hauteurs de contrôle, tailles d'icône et
    /// d'avatar, largeurs de conteneur. Valeurs recopiées de Dimensions.axaml,
    /// qui transcrit lui-même PLAN/prototype/tokens.css.</summary>
    public IReadOnlyList<EntreeToken> Dimensions { get; } =
    [
        new("RowHeightComfortable", "48 px"),
        new("RowHeightCompact", "36 px"),
        new("RowHeightHeader", "40 px"),
        new("TapTarget", "44 px"),
        new("ControlH", "38 px"),
        new("ControlHSm", "32 px"),
        new("IconXs", "14 px"),
        new("IconSm", "16 px"),
        new("IconMd", "20 px"),
        new("IconLg", "24 px"),
        new("Icon2Xl", "48 px"),
        new("AvatarSm", "24 px"),
        new("AvatarMd", "32 px"),
        new("AvatarLg", "56 px"),
        new("Avatar2Xl", "96 px"),
        new("SidebarW", "200 px"),
        new("SidebarWCollapsed", "72 px"),
        new("BrandMark", "32 px"),
        new("SwitchW", "40 px"),
        new("SwitchH", "24 px"),
        new("SwitchThumb", "18 px"),
        new("CheckboxSize", "18 px"),
        new("ContentMax", "1280 px"),
        new("SearchFieldW", "280 px"),
        new("ToastW", "340 px"),
        new("EmptyMax", "360 px"),
        new("FormW", "360 px"),
        new("ModalW", "480 px"),
        new("ModalWLg", "640 px"),
        new("FicheVoletW", "360 px"),
        new("DropdownWMin", "200 px"),
        new("PaletteW", "560 px"),
        new("PaletteListMaxH", "360 px"),
        new("TableMinW", "720 px"),
        new("StatCardW", "240 px"),
        new("DonutSize", "120 px"),
        new("DonutStrokeW", "14 px"),
        new("SettingsNavW", "220 px"),
        new("ParamInputW", "160 px"),
        new("ThemePreviewW", "88 px"),
        new("ThemePreviewH", "60 px"),
        new("SkelBtnW", "96 px"),
    ];

    /// <summary>Les 4 clés de Motion.axaml. Un export PNG ne peut pas montrer
    /// un mouvement : la galerie en montre les valeurs.</summary>
    public IReadOnlyList<EntreeToken> Mouvements { get; } =
    [
        new("DurationFast", "120 ms"),
        new("DurationBase", "180 ms"),
        new("DurationSlow", "220 ms"),
        new("EaseStandard", "cubic-bezier(0.16, 1, 0.3, 1)"),
    ];

    public IReadOnlyList<string> Icones { get; } =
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
}
