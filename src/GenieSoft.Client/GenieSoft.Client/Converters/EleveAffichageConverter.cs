using System;
using System.Globalization;
using Avalonia.Data.Converters;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.Converters;

/// <summary>Formate un <see cref="EleveApiDto"/> en "Prénom Nom (Matricule)" — même format que le
/// DataTemplate déjà utilisé pour afficher un élève dans les listes déroulantes. Sert de
/// <c>ValueMemberBinding</c> à l'<c>AutoCompleteBox</c> "Élève" de la modale "Assigner des frais"
/// (2026-10-06, audit dédié) : avec <c>FilterMode="Contains"</c>, cette chaîne composée est aussi
/// ce qui est comparé au texte tapé — rechercher par nom, prénom OU matricule fonctionne donc
/// directement, sans logique de filtre dédiée.</summary>
public sealed class EleveAffichageConverter : IValueConverter
{
    public static readonly EleveAffichageConverter Instance = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is EleveApiDto eleve ? $"{eleve.Prenom} {eleve.Nom} ({eleve.NumeroMatricule})" : string.Empty;

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
