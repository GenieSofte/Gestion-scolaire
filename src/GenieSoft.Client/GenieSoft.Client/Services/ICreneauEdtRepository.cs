using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Abstraction des opérations de lecture sur les créneaux de
/// l'emploi du temps, portée aujourd'hui par
/// <see cref="ServiceCreneauxEdt"/> (appels HTTP réels) — permet de brancher
/// plus tard un repository local (SQLite) sans changer les ViewModels qui en
/// dépendent. Lecture seule : l'écran Emploi du temps (EmploiDuTempsViewModel)
/// affiche l'emploi du temps réel d'une classe, il n'en crée ni n'en modifie
/// aucun — contrairement à GET /api/creneaux-edt?classeId=, POST et PUT
/// existent côté Api mais n'ont pas d'appelant client aujourd'hui.</summary>
public interface ICreneauEdtRepository
{
    Task<IReadOnlyList<CreneauEdtApiDto>> ObtenirCreneauxAsync(Guid? classeId, Guid? enseignantId, CancellationToken ct);
}
