using System;
using Avalonia.Media;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Contraste de couleurs selon WCAG 2.x (rapport de luminance relative).
///
/// Les ratios « sur Paper » écrits en commentaire dans Theme.Light/Dark.axaml
/// ne valent pas pour la sidebar, dont le fond est fixe (#1E4636) : ils n'étaient
/// vérifiés par aucun test (RAPPORT.md §112). Seuils : 4,5:1 pour du texte
/// courant, 3:1 pour du gros texte ou une forme graphique, 7:1 pour le niveau AAA.
/// </summary>
public static class ContrasteWcag
{
    public const double SeuilTexte = 4.5;
    public const double SeuilForme = 3.0;
    public const double SeuilTresLisible = 7.0;

    public static double Luminance(Color couleur)
    {
        static double Lineaire(byte composante)
        {
            var c = composante / 255.0;
            return c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }

        return (0.2126 * Lineaire(couleur.R)) + (0.7152 * Lineaire(couleur.G)) + (0.0722 * Lineaire(couleur.B));
    }

    /// <summary>Rapport de contraste, toujours ≥ 1, quel que soit l'ordre des deux couleurs.</summary>
    public static double Ratio(Color a, Color b)
    {
        var clair = Math.Max(Luminance(a), Luminance(b));
        var sombre = Math.Min(Luminance(a), Luminance(b));
        return (clair + 0.05) / (sombre + 0.05);
    }

    /// <summary>Couleur effectivement vue quand <paramref name="devant"/> (éventuellement translucide)
    /// est posée sur <paramref name="fond"/> (opaque).</summary>
    public static Color Compose(Color devant, Color fond)
    {
        var alpha = devant.A / 255.0;
        byte Melange(byte d, byte f) => (byte)Math.Round((d * alpha) + (f * (1 - alpha)));
        return Color.FromRgb(Melange(devant.R, fond.R), Melange(devant.G, fond.G), Melange(devant.B, fond.B));
    }
}
