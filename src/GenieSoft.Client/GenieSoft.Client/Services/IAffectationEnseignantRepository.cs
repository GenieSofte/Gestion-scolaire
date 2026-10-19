using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Abstraction des opérations sur les affectations d'enseignants
/// (classe + matière + professeur principal), portée aujourd'hui par
/// <see cref="ServiceAffectationsEnseignants"/> (appels HTTP réels) — permet
/// de brancher plus tard un repository local (SQLite) sans changer les
/// ViewModels qui en dépendent. CreerAffectationEnseignantAsync ajoutée le
/// 2026-09-20 : la modale "Modifier une classe" l'appelle réellement pour
/// assigner un titulaire (professeur principal + matière) — jusque-là,
/// POST /api/affectations-enseignants existait côté Api sans appelant client.</summary>
public interface IAffectationEnseignantRepository
{
    Task<IReadOnlyList<AffectationEnseignantApiDto>> ObtenirAffectationsEnseignantsAsync(CancellationToken ct);
    Task<Guid> CreerAffectationEnseignantAsync(CreerAffectationEnseignantApiRequest requete, CancellationToken ct);

    /// <summary>Archive (supprime logiquement) une affectation — ajoutée le 2026-10-19
    /// (Point 7.3 de l'audit) : jusqu'ici, changer de titulaire créait une nouvelle
    /// affectation sans jamais désactiver l'ancienne.</summary>
    Task ArchiverAffectationEnseignantAsync(Guid affectationEnseignantId, CancellationToken ct);
}
