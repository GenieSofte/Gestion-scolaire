using System;
using System.Collections.Generic;
using System.Linq;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;

namespace GenieSoft.Client.ViewModels.Finances;

public enum EtatSalaire { Paye, Partiel, NonPaye, SansSalairePrevu, TropPaye }

/// <summary>Un enseignant tel que l'onglet Salaires en a besoin.</summary>
public sealed record EnseignantSalaire(Guid Id, string Nom, bool Actif);

/// <summary>Un enseignant pour un mois : <see cref="Reste"/> est vide pour un salaire horaire (les heures ne sont connues qu'au paiement).</summary>
public sealed record LigneSalaire(Guid EnseignantId, string Nom, RemunerationApiDto? Remuneration, decimal Paye, decimal? Reste, EtatSalaire Etat);

/// <summary>Calcul de l'onglet Salaires de Finances (spec 2026-11-03), sans accès aux données.</summary>
public static class CalculSalaires
{
    /// <summary>Premier jour du mois de <paramref name="date"/>, en UTC (la valeur rangée dans <c>Depense.MoisPaye</c>).</summary>
    public static DateTime Mois(DateTime date) => new(date.Year, date.Month, 1, 0, 0, 0, DateTimeKind.Utc);

    /// <summary>Les enseignants actifs, plus les archivés payés ce mois-là, triés par nom. Un paiement annulé ne compte pas.</summary>
    public static IReadOnlyList<LigneSalaire> Lignes(
        DateTime mois, IReadOnlyList<EnseignantSalaire> enseignants, IReadOnlyList<RemunerationApiDto> remunerations,
        IReadOnlyList<DepenseApiDto> depenses)
    {
        var moisPaye = Mois(mois);
        var payes = depenses
            .Where(d => !d.Annulee && d.CategorieDepenseId == CategorieDepense.IdSalairesEnseignants
                        && d.EnseignantId is not null && d.MoisPaye is { } m && Mois(m) == moisPaye)
            .GroupBy(d => d.EnseignantId!.Value)
            .ToDictionary(g => g.Key, g => g.Sum(d => d.Montant));
        var prevus = remunerations.ToDictionary(r => r.EnseignantId);

        return enseignants
            .Where(e => e.Actif || payes.ContainsKey(e.Id))
            .Select(e => Ligne(e, prevus.GetValueOrDefault(e.Id), payes.GetValueOrDefault(e.Id)))
            .OrderBy(l => l.Nom, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    private static LigneSalaire Ligne(EnseignantSalaire enseignant, RemunerationApiDto? remuneration, decimal paye)
    {
        if (remuneration is null)
            return new LigneSalaire(enseignant.Id, enseignant.Nom, null, paye, null, paye > 0 ? EtatSalaire.Paye : EtatSalaire.SansSalairePrevu);

        if (remuneration.Mode == ModeRemuneration.Horaire)
            return new LigneSalaire(enseignant.Id, enseignant.Nom, remuneration, paye, null, paye > 0 ? EtatSalaire.Paye : EtatSalaire.NonPaye);

        var reste = remuneration.Montant - paye;
        var etat = reste switch
        {
            < 0 => EtatSalaire.TropPaye,
            0 => EtatSalaire.Paye,
            _ when paye > 0 => EtatSalaire.Partiel,
            _ => EtatSalaire.NonPaye,
        };
        return new LigneSalaire(enseignant.Id, enseignant.Nom, remuneration, paye, reste, etat);
    }

    /// <summary>Montant proposé par « Payer le salaire » : le reste du mois pour un mensuel, le taux × les heures pour un horaire.
    /// Vide quand il n'y a rien à proposer (mois déjà payé, heures non saisies, aucun salaire prévu).</summary>
    public static decimal? MontantPropose(RemunerationApiDto? remuneration, decimal dejaPaye, decimal? heures) => remuneration switch
    {
        { Mode: ModeRemuneration.Mensuel } r when r.Montant - dejaPaye > 0 => r.Montant - dejaPaye,
        { Mode: ModeRemuneration.Horaire } r when heures is { } h && h > 0 => decimal.Round(r.Montant * h, 2),
        _ => null,
    };
}
