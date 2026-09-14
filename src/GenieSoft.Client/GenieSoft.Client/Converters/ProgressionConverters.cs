using System;
using System.Globalization;
using Avalonia.Controls;
using Avalonia.Data.Converters;

namespace GenieSoft.Client.Converters;

/// <summary>Convertit un pourcentage de remplissage (classes.html, une valeur
/// littérale par carte : style="width:94.5%" sur .progress-fill, design-
/// system.css:662-663) en GridLength étoile pour une des deux colonnes d'un
/// Grid à 2 colonnes qui simule .progress-track/.progress-fill.
///
/// Distinct des progress-track déjà posés dans ce projet
/// (ElevesFicheView.axaml, "66*,34*" en dur sur ColumnDefinitions) : là
/// chaque écran n'affiche qu'UNE seule instance figée, donc un littéral
/// ColumnDefinitions="66*,34*" suffit. Ici (ClassesListeView, brief D2) le
/// même DataTemplate est rejoué 11 fois par un ItemsControl avec un
/// pourcentage DIFFÉRENT par carte : la largeur doit venir de la donnée, pas
/// d'un littéral XAML — d'où ce converter, appelé une fois par colonne avec
/// ConverterParameter="remplissage" ou "reste" pour sélectionner laquelle des
/// deux valeurs (p, 100-p) alimenter. Deux GridLength étoile plutôt qu'un
/// Width en pixels : le Grid se redimensionne alors avec la carte exactement
/// comme le ferait un pourcentage CSS, sans recalcul manuel.</summary>
public sealed class PourcentageEnColonneProgression : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var pourcentage = value is double d ? d : 0d;
        var poids = string.Equals(parameter as string, "reste", StringComparison.Ordinal)
            ? 100d - pourcentage
            : pourcentage;

        // Une étoile strictement positive des deux côtés : aucune des 11
        // valeurs réelles n'atteint 0 ou 100, mais un GridLength(0,Star) sur
        // les deux colonnes à la fois serait un cas dégénéré à éviter par
        // prudence plutôt qu'un cas jamais atteint à ignorer.
        return new GridLength(Math.Max(poids, 0.01), GridUnitType.Star);
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
