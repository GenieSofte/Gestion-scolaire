using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Abstraction de lecture des périodes de notation, portée
/// aujourd'hui par <see cref="ServicePeriodesNotation"/> (appel HTTP réel).
/// Lecture seule ici : leur gestion (créer/clôturer) relève des Paramètres
/// académiques, hors périmètre de l'écran Notes.</summary>
public interface IPeriodeNotationRepository
{
    Task<IReadOnlyList<PeriodeNotationApiDto>> ObtenirPeriodesNotationAsync(CancellationToken ct);
}
