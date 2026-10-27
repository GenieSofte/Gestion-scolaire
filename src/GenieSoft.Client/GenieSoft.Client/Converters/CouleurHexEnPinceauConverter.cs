using System;
using System.Globalization;
using System.Text.RegularExpressions;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace GenieSoft.Client.Converters;

/// <summary>« #RRGGBB » (couleurs du drapeau, RAPPORT.md §127.10) → pinceau uni ; toute autre valeur donne un pinceau
/// transparent plutôt qu'une erreur de liaison. Le ViewModel garde des chaînes : il ne manipule aucun type Avalonia.</summary>
public sealed partial class CouleurHexEnPinceauConverter : IValueConverter
{
    public static readonly CouleurHexEnPinceauConverter Instance = new();

    [GeneratedRegex("^#[0-9A-Fa-f]{6}$")]
    private static partial Regex FormatCouleur();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is string texte && FormatCouleur().IsMatch(texte) && Color.TryParse(texte, out var couleur)
            ? new SolidColorBrush(couleur)
            : Brushes.Transparent;

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
