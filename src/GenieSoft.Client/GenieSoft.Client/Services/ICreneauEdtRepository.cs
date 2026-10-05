using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Abstraction des opérations sur les créneaux de l'emploi du
/// temps, portée aujourd'hui par <see cref="ServiceCreneauxEdt"/> (appels
/// HTTP réels) — permet de brancher plus tard un repository local (SQLite)
/// sans changer les ViewModels qui en dépendent. Création et modification
/// ajoutées le 2026-09-21 (module Emploi du temps, recommandation UX/UI
/// validée) : POST et PUT existaient déjà côté Api (CreneauxEdtController)
/// sans appelant client — seule la lecture l'était jusqu'ici.</summary>
public interface ICreneauEdtRepository
{
    Task<IReadOnlyList<CreneauEdtApiDto>> ObtenirCreneauxAsync(Guid? classeId, Guid? enseignantId, CancellationToken ct);

    Task<Guid> CreerCreneauAsync(CreerCreneauApiRequest requete, CancellationToken ct);

    Task ModifierCreneauAsync(Guid creneauId, ModifierCreneauApiRequest requete, CancellationToken ct);

    /// <summary>Archive (supprime logiquement) un créneau — ajouté le
    /// 2026-10-05 (revue d'équipe, module Emploi du temps) : jusqu'ici, un
    /// créneau créé par erreur ne pouvait jamais être retiré de l'emploi du
    /// temps, seulement réécrit en autre chose.</summary>
    Task ArchiverCreneauAsync(Guid creneauId, CancellationToken ct);
}
