using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.Tests;

/// <summary>Dépôt de créneaux en lecture seule, pour les tests de ViewModels qui exigent un
/// <see cref="ICreneauEdtRepository"/> (la fiche classe en lit les créneaux pour résumer son emploi du
/// temps). Filtre comme le vrai service : par classe et/ou par enseignant. Vide par défaut.</summary>
internal sealed class DepotCreneauxFixe(IReadOnlyList<CreneauEdtApiDto>? creneaux = null) : ICreneauEdtRepository
{
    public Task<IReadOnlyList<CreneauEdtApiDto>> ObtenirCreneauxAsync(Guid? classeId, Guid? enseignantId, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<CreneauEdtApiDto>>(
            (creneaux ?? [])
                .Where(c => (classeId is null || c.ClasseId == classeId) && (enseignantId is null || c.EnseignantId == enseignantId))
                .ToList());

    public Task<Guid> CreerCreneauAsync(CreerCreneauApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    public Task ModifierCreneauAsync(Guid creneauId, ModifierCreneauApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    public Task ArchiverCreneauAsync(Guid creneauId, CancellationToken ct) => throw new NotSupportedException();
}
