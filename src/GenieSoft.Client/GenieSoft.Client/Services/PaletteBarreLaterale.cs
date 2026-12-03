using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Media;
using GenieSoft.Client.Configuration;

namespace GenieSoft.Client.Services;

/// <summary>Une couleur de barre latérale : fond, trois encres, creux, trait et élément actif. Toutes AA (≥ 4,5:1) sur leur fond,
/// vérifiées par PaletteBarreLateraleTests.</summary>
public sealed record PaletteBarre(string Cle, string Nom, string Fond, string Encre, string EncreAttenuee, string EncrePale,
    string Creux, string Trait, string Actif);

/// <summary>Travail 9b : la couleur de la barre latérale, choisie par poste (preferences.json). L'espace principal reste celui du thème.
/// On recolore les pinceaux « Sidebar* » d'AppShell.axaml : tout ce qui les utilise change aussitôt, sans redémarrer.</summary>
public static class PaletteBarreLaterale
{
    public const string ParDefaut = "bleu-nuit";

    public static IReadOnlyList<PaletteBarre> Toutes { get; } =
    [
        new("bleu-nuit", "Bleu nuit", "#17233A", "#FBFAF7", "#D6DDE8", "#B3C0D4", "#1E2D49", "#3E5578", "#263A5E"),
        new("sauge", "Sauge", "#1E4636", "#FBFAF7", "#D8DDD8", "#B9C4BD", "#24523B", "#4C7560", "#2A5943"),
        new("ardoise", "Ardoise", "#2B3036", "#FBFAF7", "#DADDE1", "#BCC2C9", "#343A41", "#59616B", "#3B424A"),
        new("or", "Or", "#4A3A12", "#FFFBF0", "#EDE4C8", "#E0D2A8", "#574517", "#7D6A3A", "#64501C"),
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
    }

    private static void Recolorer(Application app, string cle, string couleur)
    {
        if (app.TryGetResource(cle, null, out var r) && r is SolidColorBrush pinceau)
            pinceau.Color = Color.Parse(couleur);
    }
}
