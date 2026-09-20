using System;
using System.Collections.Generic;
using System.Linq;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.Matieres;

/// <summary>Calculs partagés entre MatieresListeViewModel (colonnes Cycles/
/// Coefficient du tableau) et MatieresFicheViewModel (résumé de l'en-tête de
/// la fiche) : un coefficient de matière est rattaché à un niveau de classe
/// ET une année scolaire (voir CoefficientMatiere côté domaine), donc
/// "Cycles" et "Coefficient" ne sont jamais des champs à lire directement,
/// toujours des résumés dérivés des coefficients réellement configurés.</summary>
internal static class CalculsMatiere
{
    public static string CalculerCyclesAffiche(
        IReadOnlyList<CoefficientMatiereApiDto> coefficients, IReadOnlyDictionary<Guid, CycleApi> cycleParNiveau)
    {
        if (coefficients.Count == 0) return "Non configuré";

        var cycles = coefficients
            .Select(c => cycleParNiveau.GetValueOrDefault(c.NiveauClasseId))
            .Distinct()
            .OrderBy(c => c)
            .Select(LibelleCycle);

        return string.Join(", ", cycles);
    }

    private static string LibelleCycle(CycleApi cycle) => cycle switch
    {
        CycleApi.Primaire => "Primaire",
        CycleApi.College => "Collège",
        CycleApi.Lycee => "Lycée",
        _ => "—",
    };

    public static string CalculerCoefficientAffiche(IReadOnlyList<CoefficientMatiereApiDto> coefficients)
    {
        if (coefficients.Count == 0) return "—";

        var valeurs = coefficients.Select(c => c.Coefficient).Distinct().ToList();
        if (valeurs.Count == 1) return valeurs[0].ToString("0.##");

        return $"{valeurs.Min():0.##} – {valeurs.Max():0.##}";
    }
}
