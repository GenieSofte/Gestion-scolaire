using System;
using System.Collections.Generic;
using System.Linq;
using GenieSoft.Domain.Regles;

namespace GenieSoft.Client.ViewModels.Notes;

/// <summary>Une note d'un élève pour une évaluation, telle que le calcul de moyenne la lit : sa valeur (ou son absence), le barème et le coefficient de l'évaluation.</summary>
public readonly record struct ElementMoyenne(decimal? Valeur, bool Absent, decimal Bareme, decimal Coefficient);

/// <summary>Calculs d'affichage de la saisie des notes (RAPPORT.md §110). La moyenne reproduit EXACTEMENT la pondération du serveur (<c>GenererSynthesesPeriodeHandler</c>) : une absence compte 0, une note renseignée est
/// ramenée sur 20 puis pondérée par le coefficient de son évaluation, une cellule vide (« Non noté ») est exclue. Le résultat est arrondi à deux décimales, comme sur le bulletin.</summary>
public static class CalculsNotes
{
    /// <summary>La moyenne sur 20 d'un élève pour les éléments donnés, ou null s'il n'y en a aucun de noté ni d'absent.</summary>
    public static decimal? Moyenne(IEnumerable<ElementMoyenne> elements)
    {
        decimal sommePonderee = 0;
        decimal sommeCoefficients = 0;

        foreach (var element in elements)
        {
            decimal normalisee;
            if (element.Absent)
            {
                normalisee = 0m;
            }
            else if (element.Valeur is { } valeur && element.Bareme > 0)
            {
                normalisee = valeur / element.Bareme * 20m;
            }
            else
            {
                continue;
            }

            sommePonderee += normalisee * element.Coefficient;
            sommeCoefficients += element.Coefficient;
        }

        return sommeCoefficients > 0 ? Math.Round(sommePonderee / sommeCoefficients, 2, MidpointRounding.AwayFromZero) : null;
    }

    /// <summary>« 12,4 » ou « 12,35 » (jamais de zéro inutile), « — » quand il n'y a pas de moyenne.</summary>
    public static string FormaterMoyenne(decimal? moyenne) =>
        moyenne is { } m ? ReglesNote.FormaterNombre(Math.Round(m, 2, MidpointRounding.AwayFromZero)) : "—";

    /// <summary>Une note ou un barème à la française : « 14,5 ».</summary>
    public static string FormaterNote(decimal valeur) => ReglesNote.FormaterNombre(valeur);

    /// <summary>« 1 note », « 3 notes ».</summary>
    public static string Pluriel(int nombre, string singulier, string pluriel) => $"{nombre} {(nombre > 1 ? pluriel : singulier)}";
}
