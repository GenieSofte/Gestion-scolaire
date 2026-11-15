using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;

namespace GenieSoft.Client.Controls;

/// <summary>Texte qui écrit <see cref="Complet"/> s'il tient sur <see cref="LignesMax"/> lignes dans la largeur disponible,
/// sinon <see cref="Abrege"/> (même stratégie que le PDF de l'emploi du temps : « Sciences de la Vie et de la Terre » → « SVT »).</summary>
public class TexteAbregeable : TextBlock
{
    public static readonly StyledProperty<string?> CompletProperty = AvaloniaProperty.Register<TexteAbregeable, string?>(nameof(Complet));
    public static readonly StyledProperty<string?> AbregeProperty = AvaloniaProperty.Register<TexteAbregeable, string?>(nameof(Abrege));
    public static readonly StyledProperty<int> LignesMaxProperty = AvaloniaProperty.Register<TexteAbregeable, int>(nameof(LignesMax), 1);

    static TexteAbregeable() => AffectsMeasure<TexteAbregeable>(CompletProperty, AbregeProperty, LignesMaxProperty);

    protected override Type StyleKeyOverride => typeof(TextBlock);

    public string? Complet { get => GetValue(CompletProperty); set => SetValue(CompletProperty, value); }
    public string? Abrege { get => GetValue(AbregeProperty); set => SetValue(AbregeProperty, value); }
    public int LignesMax { get => GetValue(LignesMaxProperty); set => SetValue(LignesMaxProperty, value); }

    protected override Size MeasureOverride(Size availableSize)
    {
        var texte = Complet ?? "";
        if (!string.IsNullOrEmpty(Abrege) && Abrege != texte && !double.IsInfinity(availableSize.Width))
        {
            using var mise = new TextLayout(texte, new Typeface(FontFamily, FontStyle, FontWeight), FontSize, null,
                TextAlignment.Center, TextWrapping.Wrap, maxWidth: Math.Max(1, availableSize.Width - Padding.Left - Padding.Right));
            if (mise.TextLines.Count > LignesMax) texte = Abrege;
        }

        if (Text != texte) SetCurrentValue(TextProperty, texte);
        return base.MeasureOverride(availableSize);
    }
}
