using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.Tests;

/// <summary>Dépôt d'années scolaires sans aucune année, pour les tests de ViewModels qui
/// exigent un <see cref="IAnneeScolaireRepository"/> sans en dépendre (ex. la liste des classes,
/// dont le bouton « Dupliquer » lit les années mais que ces tests n'exercent pas).</summary>
internal sealed class DepotAnneesScolairesVide : IAnneeScolaireRepository
{
    public Task<IReadOnlyList<AnneeScolaireApiDto>> ObtenirAnneesScolairesAsync(CancellationToken ct)
        => Task.FromResult<IReadOnlyList<AnneeScolaireApiDto>>([]);

    public Task<Guid> CreerAnneeScolaireAsync(CreerAnneeScolaireApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    public Task ModifierAnneeScolaireAsync(Guid anneeScolaireId, ModifierAnneeScolaireApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    public Task ArchiverAnneeScolaireAsync(Guid anneeScolaireId, CancellationToken ct) => throw new NotSupportedException();
}
