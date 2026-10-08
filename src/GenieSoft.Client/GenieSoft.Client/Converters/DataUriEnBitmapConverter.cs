using System;
using System.Globalization;
using System.IO;
using Avalonia.Data.Converters;
using Avalonia.Media.Imaging;

namespace GenieSoft.Client.Converters;

/// <summary>Data URI base64 ("data:image/png;base64,...", voir
/// ParametresGeneralViewModel.LogoUrl, RAPPORT.md §73) → Bitmap. Distinct de
/// CheminFichierEnBitmapConverter (chemin de fichier LOCAL, pas un data URI).
/// Null/vide/décodage invalide → null plutôt que lever, même convention :
/// un logo manquant ou corrompu retombe sur le placeholder, jamais sur un
/// écran cassé.</summary>
public sealed class DataUriEnBitmapConverter : IValueConverter
{
    public static readonly DataUriEnBitmapConverter Instance = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not string dataUri || string.IsNullOrWhiteSpace(dataUri))
            return null;

        var virgule = dataUri.IndexOf(',');
        if (!dataUri.StartsWith("data:", StringComparison.Ordinal) || virgule < 0)
            return null;

        try
        {
            var octets = System.Convert.FromBase64String(dataUri[(virgule + 1)..]);
            using var flux = new MemoryStream(octets);
            return new Bitmap(flux);
        }
        catch (Exception ex) when (ex is FormatException or IOException or NotSupportedException or ArgumentException)
        {
            return null;
        }
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
