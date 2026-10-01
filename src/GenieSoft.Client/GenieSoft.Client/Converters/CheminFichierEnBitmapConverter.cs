using System;
using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media.Imaging;

namespace GenieSoft.Client.Converters;

/// <summary>Chemin de fichier local (string?) → Bitmap (aperçu de la photo
/// d'élève, ElevesNouveauView). Null/vide/fichier illisible → null plutôt
/// que lever : un aperçu manquant retombe sur le placeholder de l'avatar,
/// jamais sur un écran cassé.</summary>
public sealed class CheminFichierEnBitmapConverter : IValueConverter
{
    public static readonly CheminFichierEnBitmapConverter Instance = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not string chemin || string.IsNullOrWhiteSpace(chemin))
            return null;

        try
        {
            return new Bitmap(chemin);
        }
        catch (Exception ex) when (ex is System.IO.IOException or NotSupportedException or ArgumentException)
        {
            return null;
        }
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
