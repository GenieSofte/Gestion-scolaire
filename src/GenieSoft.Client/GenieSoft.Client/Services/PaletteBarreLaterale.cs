using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;
using GenieSoft.Client.Configuration;

namespace GenieSoft.Client.Services;

/// <summary>Une couleur de barre latérale : fond, trois encres, creux, trait et élément actif. Toutes AA (≥ 4,5:1) sur leur fond,
/// vérifiées par PaletteBarreLateraleTests.</summary>
public sealed record PaletteBarre(string Cle, string Nom, string Fond, string Encre, string EncreAttenuee, string EncrePale,
    string Creux, string Trait, string Actif, Accent Clair, Accent Sombre);

/// <summary>Travail 12 : la couleur de marque qui suit la barre (boutons, progression, liens, focus, sélection), pour un thème.
/// Principal : AA (≥ 4,5:1) sur le papier du thème et avec le texte des boutons. Le vert « réussi » (SuccessBrush) n'en fait pas partie.</summary>
public sealed record Accent(string Principal, string Fonce, string Pale, string PaleFort);

/// <summary>Travail 9b : la couleur de la barre latérale, choisie par poste (preferences.json). L'espace principal reste celui du thème.
/// On recolore les pinceaux « Sidebar* » d'AppShell.axaml : tout ce qui les utilise change aussitôt, sans redémarrer.</summary>
public static class PaletteBarreLaterale
{
    public const string ParDefaut = "bleu-nuit";

    public static IReadOnlyList<PaletteBarre> Toutes { get; } =
    [
        new("bleu-nuit", "Bleu nuit", "#17233A", "#FBFAF7", "#D6DDE8", "#B3C0D4", "#1E2D49", "#3E5578", "#263A5E",
            new("#2B5C9E", "#1F4478", "#E8EFF8", "#D3E0F1"), new("#8FB4E3", "#B8D0EF", "#1B2A3D", "#233650")),
        new("sauge", "Sauge", "#1E4636", "#FBFAF7", "#D8DDD8", "#B9C4BD", "#24523B", "#4C7560", "#2A5943",
            new("#2D6A4F", "#1E4636", "#EAF2ED", "#D7E8DE"), new("#8FBFA8", "#B7DBC7", "#1E332A", "#26402F")),
        new("ardoise", "Ardoise", "#2B3036", "#FBFAF7", "#DADDE1", "#BCC2C9", "#343A41", "#59616B", "#3B424A",
            new("#4A5563", "#343C46", "#EDEFF2", "#DDE1E6"), new("#AAB4C0", "#CBD2DA", "#22282E", "#2C333B")),
        new("or", "Or", "#4A3A12", "#FFFBF0", "#EDE4C8", "#E0D2A8", "#574517", "#7D6A3A", "#64501C",
            new("#85600F", "#6B4E0E", "#FAF1DC", "#F2E2BC"), new("#E0B85C", "#EED29A", "#2E2614", "#3A301A")),
        new("blanc", "Blanc clair", "#FFFFFF", "#1F2933", "#3E4A57", "#56626F", "#F2F4F7", "#8A96A3", "#E3ECF9",
            new("#1F5FBF", "#174A96", "#E8F0FC", "#D2E2F8"), new("#8CB4F0", "#B6CFF5", "#182437", "#203049")),
    ];

    public static string Selectionnee { get; private set; } = Trouver(PreferencesLocales.Charger().BarreLaterale).Cle;

    /// <summary>Une clé inconnue (fichier modifié à la main, ancienne version) retombe sur la palette par défaut.</summary>
    public static PaletteBarre Trouver(string? cle) => Toutes.FirstOrDefault(p => p.Cle == cle) ?? Toutes[0];

    /// <summary>Applique la palette enregistrée (démarrage).</summary>
    public static void AppliquerEnregistree() => Appliquer(Trouver(Selectionnee));

    /// <summary>Applique et enregistre. Faux si l'enregistrement échoue : la couleur reste appliquée pour cette session.</summary>
    public static bool Definir(string cle)
    {
        var palette = Trouver(cle);
        Selectionnee = palette.Cle;
        Appliquer(palette);
        try
        {
            (PreferencesLocales.Charger() with { BarreLaterale = palette.Cle }).Enregistrer();
            return true;
        }
        catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static void Appliquer(PaletteBarre p)
    {
        if (Application.Current is not { } app) return;
        Recolorer(app, "SidebarBgBrush", p.Fond);
        Recolorer(app, "SidebarInkBrush", p.Encre);
        Recolorer(app, "SidebarInkMutedBrush", p.EncreAttenuee);
        Recolorer(app, "SidebarInkFaintBrush", p.EncrePale);
        Recolorer(app, "SidebarSunkenBrush", p.Creux);
        Recolorer(app, "SidebarLineBrush", p.Trait);
        Recolorer(app, "SidebarActifBrush", p.Actif);
        var fond = Color.Parse(p.Fond);
        // Travail 12 : sur une barre claire (Blanc), la marque d'origine ; sur une barre foncée, la marque inversée.
        app.Resources["SidebarMarqueVariante"] = fond.R + fond.G + fond.B > 3 * 160 ? GenieSoft.Client.Controls.VarianteMarque.Couleur : GenieSoft.Client.Controls.VarianteMarque.Inversee;
        Recolorer(app, "AuthBrandBgBrush", p.Fond);
        Recolorer(app, "AuthBrandFgBrush", p.Encre);
        // L'accent dépend du thème : on remplace les entrées des deux dictionnaires de thème, que les DynamicResource relisent aussitôt.
        foreach (var (variante, accent) in new[] { (ThemeVariant.Light, p.Clair), (ThemeVariant.Dark, p.Sombre) })
        {
            if (!app.Resources.ThemeDictionaries.TryGetValue(variante, out var dico)) continue;
            Poser(dico, "Sage600Brush", accent.Principal);
            Poser(dico, "Sage700Brush", accent.Fonce);
            Poser(dico, "SageTintBrush", accent.Pale);
            Poser(dico, "SageTintStrongBrush", accent.PaleFort);
            Poser(dico, "FocusRingBrush", accent.Principal);
            Poser(dico, "SelectedBgBrush", accent.Pale);
        }
    }

    private static void Poser(IThemeVariantProvider dico, string cle, string couleur)
    {
        if (dico is IResourceDictionary d) d[cle] = new SolidColorBrush(Color.Parse(couleur));
    }

    // Les pinceaux compilés depuis le XAML ne se repeignent pas : on pose les nôtres, modifiables, au niveau de l'application
    // (prioritaires sur les dictionnaires fusionnés). Posés au démarrage, avant la barre, ses alias StaticResource les reprennent.
    private static void Recolorer(Application app, string cle, string couleur)
    {
        if (app.Resources.TryGetValue(cle, out var r) && r is SolidColorBrush pinceau)
            pinceau.Color = Color.Parse(couleur);
        else
            app.Resources[cle] = new SolidColorBrush(Color.Parse(couleur));
    }
}
