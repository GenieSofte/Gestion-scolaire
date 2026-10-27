using System;
using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media.Imaging;

namespace GenieSoft.Client.Converters;

/// <summary>Chemin de fichier local ou data URI (photo d'élève tirée de la base, RAPPORT.md §127.6, lot 5) → Bitmap.
/// Null/vide/illisible → null plutôt que lever : un aperçu manquant retombe sur le placeholder de l'avatar, jamais sur un écran cassé.</summary>
public sealed class CheminFichierEnBitmapConverter : IValueConverter
{
    public static readonly CheminFichierEnBitmapConverter Instance = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not string chemin || string.IsNullOrWhiteSpace(chemin))
            return null;

        try
        {
            var virgule = chemin.IndexOf(',');
            if (chemin.StartsWith("data:image/", StringComparison.Ordinal) && virgule > 0)
            {
                using var flux = new System.IO.MemoryStream(System.Convert.FromBase64String(chemin[(virgule + 1)..]));
                return new Bitmap(flux);
            }

            return new Bitmap(chemin);
        }
        catch (Exception ex) when (ex is System.IO.IOException or NotSupportedException or ArgumentException or FormatException)
        {
            return null;
        }
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
