using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Abstraction des opérations sur les catégories de dépense (Eau, Électricité, Travaux…),
/// portée soit par <see cref="ServiceCategoriesDepense"/> (appel HTTP réel) soit par
/// <see cref="ServiceCategoriesDepenseLocal"/> (SQLite local, source de vérité hors-ligne).</summary>
public interface ICategorieDepenseRepository
{
    Task<IReadOnlyList<CategorieDepenseApiDto>> ObtenirCategoriesDepenseAsync(CancellationToken ct);
    Task<Guid> CreerCategorieDepenseAsync(CreerCategorieDepenseApiRequest requete, CancellationToken ct);
    Task ArchiverCategorieDepenseAsync(Guid id, CancellationToken ct);
}
