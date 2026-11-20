using System;
using System.Collections.Generic;
using System.Linq;

namespace GenieSoft.Client.ViewModels.Statistiques;

/// <summary>Les chiffres de la vue Statistiques filtrée, en nombres bruts : le PDF et le classeur Excel lisent la même photographie
/// que l'écran, jamais un recalcul à part.</summary>
public sealed record RapportStatistiques(
    string Ecole, byte[]? Logo, string Annee, string Cycle, string Classe, string Sexe, DateTime EditeLe, string EditePar,
    int Effectif, int NombreClasses, int? Filles, int? Garcons,
    IReadOnlyList<ResultatExamenRapport> Examens, IReadOnlyList<LigneAgeRapport> Ages, IReadOnlyList<LigneClasseRapport> Classes)
{
    public int Admis => Examens.Sum(e => e.Admis);
    public int AvecResultat => Examens.Sum(e => e.Admis + e.Ajournes);
    /// <summary>Taux de réussite global (admis sur admis + ajournés), null sans résultat.</summary>
    public double? TauxReussite => AvecResultat == 0 ? null : (double)Admis / AvecResultat;

    public string NomFichier(string extension)
    {
        static string Propre(string s) => new(s.Select(c => char.IsLetterOrDigit(c) ? c : '-').ToArray());
        var cycle = Cycle.StartsWith("Tous", StringComparison.Ordinal) ? "" : "_" + Propre(Cycle);
        return $"Statistiques_{Propre(Ecole)}_{Propre(Annee)}{cycle}_{EditeLe:yyyy-MM-dd}.{extension}".Replace("--", "-");
    }
}

/// <summary>Un examen de l'année (BEPC, Baccalauréat). <see cref="Disponible"/> faux : aucune session ou aucun candidat.</summary>
public sealed record ResultatExamenRapport(string Nom, bool Disponible, int Admis, int Ajournes, int EnAttente)
{
    public int Inscrits => Admis + Ajournes + EnAttente;
    public double? Taux => Admis + Ajournes == 0 ? null : (double)Admis / (Admis + Ajournes);
}

public sealed record LigneAgeRapport(string Tranche, int Effectif);

public sealed record LigneClasseRapport(string Cycle, string Classe, int Effectif, int Filles, int Garcons);
