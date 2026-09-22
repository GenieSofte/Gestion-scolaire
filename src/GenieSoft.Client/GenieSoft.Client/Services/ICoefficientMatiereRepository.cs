using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Abstraction des opérations sur les coefficients de matière (par
/// niveau de classe et année scolaire), portée aujourd'hui par
/// <see cref="ServiceCoefficientsMatiere"/> (appels HTTP réels) — permet de
/// brancher plus tard un repository local (SQLite) sans changer les
/// ViewModels qui en dépendent.</summary>
public interface ICoefficientMatiereRepository
{
    Task<IReadOnlyList<CoefficientMatiereApiDto>> ObtenirCoefficientsAsync(CancellationToken ct);
    Task<Guid> CreerCoefficientAsync(CreerCoefficientMatiereApiRequest requete, CancellationToken ct);
}
