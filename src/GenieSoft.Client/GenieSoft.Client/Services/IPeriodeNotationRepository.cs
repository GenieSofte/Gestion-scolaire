using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Abstraction des périodes de notation, portée soit par
/// <see cref="ServicePeriodesNotation"/> (appel HTTP réel) soit par
/// <see cref="ServicePeriodesNotationLocal"/> (SQLite local, source de
/// vérité hors-ligne). La création a été ajoutée le 2026-09-21 (refonte
/// Paramètres, onglet Académique) — aucune clôture n'existe côté serveur,
/// une période créée garde ses dates.</summary>
public interface IPeriodeNotationRepository
{
    Task<IReadOnlyList<PeriodeNotationApiDto>> ObtenirPeriodesNotationAsync(CancellationToken ct);

    Task<Guid> CreerPeriodeNotationAsync(CreerPeriodeNotationApiRequest requete, CancellationToken ct);

    Task ModifierPeriodeNotationAsync(Guid periodeNotationId, ModifierPeriodeNotationApiRequest requete, CancellationToken ct);

    Task ArchiverPeriodeNotationAsync(Guid periodeNotationId, CancellationToken ct);
}
