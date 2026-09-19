using System;
using System.Globalization;
using Avalonia.Data;
using Avalonia.Data.Converters;

namespace GenieSoft.Client.Converters;

/// <summary>Pilote un groupe de RadioButton par une seule propriété d'enum :
/// Convert retourne vrai si la valeur liée égale ConverterParameter,
/// ConvertBack retourne ConverterParameter quand IsChecked devient vrai (ne
/// fait rien quand il devient faux — le passage à l'option cochée suivante
/// du même GroupName déclenchera son propre ConvertBack).</summary>
public sealed class EnumEgalConverter : IValueConverter
{
    public static readonly EnumEgalConverter Instance = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is not null && value.Equals(parameter);

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is true ? parameter : BindingOperations.DoNothing;
}
