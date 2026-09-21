using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Abstraction des périodes de notation, portée aujourd'hui par
/// <see cref="ServicePeriodesNotation"/> (appel HTTP réel). La création a
/// été ajoutée le 2026-09-21 (refonte Paramètres, onglet Académique) —
/// aucune modification/clôture n'existe côté serveur, une période créée
/// garde ses dates.</summary>
public interface IPeriodeNotationRepository
{
    Task<IReadOnlyList<PeriodeNotationApiDto>> ObtenirPeriodesNotationAsync(CancellationToken ct);

    Task<Guid> CreerPeriodeNotationAsync(CreerPeriodeNotationApiRequest requete, CancellationToken ct);

    Task ModifierPeriodeNotationAsync(Guid periodeNotationId, ModifierPeriodeNotationApiRequest requete, CancellationToken ct);

    Task ArchiverPeriodeNotationAsync(Guid periodeNotationId, CancellationToken ct);
}
