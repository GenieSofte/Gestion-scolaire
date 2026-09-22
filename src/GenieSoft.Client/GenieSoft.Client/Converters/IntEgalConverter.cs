using System;
using System.Globalization;
using Avalonia.Data.Converters;

namespace GenieSoft.Client.Converters;

/// <summary>Vrai si la valeur entière liée égale ConverterParameter (une
/// chaîne convertie en int, ConverterParameter n'a pas de forme typée en
/// XAML) — sert à poser une classe de style par index sans passer par un
/// enum ni 4 propriétés booléen dédiées (voir Border.bloc-creneau.teinte-N,
/// EmploiDuTempsView.axaml). Lecture seule : contrairement à
/// EnumEgalConverter, aucun consommateur n'a besoin de ConvertBack (aucun
/// RadioButton piloté par un entier dans ce projet).</summary>
public sealed class IntEgalConverter : IValueConverter
{
    public static readonly IntEgalConverter Instance = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is int entier && parameter is not null && int.TryParse(parameter.ToString(), out var cible) && entier == cible;

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
