using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Abstraction des opérations sur les années scolaires, portée
/// aujourd'hui par <see cref="ServiceAnneesScolaires"/> (appel HTTP réel) —
/// permet de brancher plus tard un repository local (SQLite) sans changer les
/// ViewModels qui en dépendent. La création a été ajoutée le 2026-09-21
/// (refonte Paramètres, onglet Académique) — aucune modification n'existe
/// côté serveur, une année scolaire créée garde ses dates.</summary>
public interface IAnneeScolaireRepository
{
    Task<IReadOnlyList<AnneeScolaireApiDto>> ObtenirAnneesScolairesAsync(CancellationToken ct);

    Task<Guid> CreerAnneeScolaireAsync(CreerAnneeScolaireApiRequest requete, CancellationToken ct);

    Task ModifierAnneeScolaireAsync(Guid anneeScolaireId, ModifierAnneeScolaireApiRequest requete, CancellationToken ct);

    Task ArchiverAnneeScolaireAsync(Guid anneeScolaireId, CancellationToken ct);
}
