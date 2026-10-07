using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Abstraction des opérations sur les dépenses de l'établissement, portée soit par
/// <see cref="ServiceDepenses"/> (appel HTTP réel) soit par <see cref="ServiceDepensesLocal"/>
/// (SQLite local, source de vérité hors-ligne).</summary>
public interface IDepenseRepository
{
    Task<IReadOnlyList<DepenseApiDto>> ObtenirDepensesAsync(CancellationToken ct);
    Task<Guid> CreerDepenseAsync(CreerDepenseApiRequest requete, CancellationToken ct);
    Task AnnulerDepenseAsync(Guid id, string motifAnnulation, CancellationToken ct);
}
