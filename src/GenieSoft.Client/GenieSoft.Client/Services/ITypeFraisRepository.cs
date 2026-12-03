using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Abstraction des opérations sur les types de frais (Scolarité,
/// Cantine, Transport…), portée aujourd'hui par
/// <see cref="ServiceTypesFrais"/> (appel HTTP réel).</summary>
public interface ITypeFraisRepository
{
    Task<IReadOnlyList<TypeFraisApiDto>> ObtenirTypesFraisAsync(CancellationToken ct);
    Task<Guid> CreerTypeFraisAsync(CreerTypeFraisApiRequest requete, CancellationToken ct);

    /// <summary>Archive un type de frais personnalisé (2026-10-06, audit dédié) — un type système
    /// ne peut pas être archivé.</summary>
    Task ArchiverTypeFraisAsync(Guid id, CancellationToken ct);

    /// <summary>Corrige le nom d'un type de frais personnalisé (RAPPORT.md §100, Phase 1) : ses tarifs et échéanciers suivent, ils pointent vers
    /// l'identifiant. Opération du poste (hors ligne) ; aucun point d'accès REST n'existe encore (Phase 2).</summary>
    Task RenommerTypeFraisAsync(Guid id, string nom, CancellationToken ct);

    /// <summary>Annule l'archivage d'un type de frais (RAPPORT.md §100, Phase 1). Les tarifs retirés avec lui ne reviennent pas.</summary>
    Task RestaurerTypeFraisAsync(Guid id, CancellationToken ct);

    /// <summary>Passe un type propre à l'établissement en « payé à chaque période » (vrai) ou « payé une seule fois par an » (faux). Opération du poste,
    /// comme le renommage.</summary>
    Task DefinirRecurrenceTypeFraisAsync(Guid id, bool recurrent, CancellationToken ct);

    /// <summary>Finances, Travail 2c : passe un type en obligatoire (facturé d'office, exige au moins un tarif) ou facultatif. Rend le nombre de frais
    /// facturés d'office par ce passage.</summary>
    Task<int> DefinirObligatoireTypeFraisAsync(Guid id, bool obligatoire, CancellationToken ct) => Task.FromResult(0);
}
