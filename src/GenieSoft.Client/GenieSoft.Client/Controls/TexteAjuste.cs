using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;

namespace GenieSoft.Client.Controls;

/// <summary>Texte qui tient toujours dans sa case de hauteur fixe (appréciation du chef d'établissement sur le bulletin,
/// RAPPORT.md §238) : la police descend de <see cref="TailleMax"/> vers <see cref="TailleMin"/> jusqu'à ce que tout le texte
/// entre ; au-delà, <see cref="TextBlock.TextTrimming"/> coupe la fin. La case garde ainsi la même taille sur tous les bulletins.</summary>
public class TexteAjuste : TextBlock
{
    public static readonly StyledProperty<double> TailleMaxProperty = AvaloniaProperty.Register<TexteAjuste, double>(nameof(TailleMax), 12.67);
    public static readonly StyledProperty<double> TailleMinProperty = AvaloniaProperty.Register<TexteAjuste, double>(nameof(TailleMin), 9);

    static TexteAjuste() => AffectsMeasure<TexteAjuste>(TailleMaxProperty, TailleMinProperty);

    protected override Type StyleKeyOverride => typeof(TextBlock);

    public double TailleMax { get => GetValue(TailleMaxProperty); set => SetValue(TailleMaxProperty, value); }
    public double TailleMin { get => GetValue(TailleMinProperty); set => SetValue(TailleMinProperty, value); }

    protected override Size MeasureOverride(Size availableSize)
    {
        var largeur = availableSize.Width - Padding.Left - Padding.Right;
        var hauteur = availableSize.Height - Padding.Top - Padding.Bottom;
        var taille = TailleMax;
        if (!string.IsNullOrEmpty(Text) && !double.IsInfinity(largeur) && !double.IsInfinity(hauteur))
        {
            var police = new Typeface(FontFamily, FontStyle, FontWeight, FontStretch);
            while (taille > TailleMin && Hauteur(police, taille, Math.Max(1, largeur)) > hauteur)
            {
                taille = Math.Max(TailleMin, taille - 0.25);
            }
        }

        if (!FontSize.Equals(taille)) SetCurrentValue(FontSizeProperty, taille);
        return base.MeasureOverride(availableSize);
    }

    private double Hauteur(Typeface police, double taille, double largeur)
    {
        using var mise = new TextLayout(Text, police, taille, null, TextAlignment, TextWrapping.Wrap,
            maxWidth: largeur, lineHeight: LineHeight, letterSpacing: LetterSpacing, fontFeatures: FontFeatures);
        return mise.Height;
    }
}
