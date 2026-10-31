using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Data;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'IChangementsSortantsRepository —
/// seule implémentation possible, voir l'interface.</summary>
public sealed class ServiceChangementsSortantsLocal : IChangementsSortantsRepository
{
    public async Task<IReadOnlyList<ElementQuarantaineDto>> ObtenirEnQuarantaineAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalChangementSortantRepository(contexte);
        var elements = await repository.ObtenirEnQuarantaineAsync(ct);

        return elements.Select(e => new ElementQuarantaineDto(
            e.Id, e.NomTable, e.EnregistrementId, e.TypeOperation, e.DateEnregistrement,
            e.NbTentatives, e.DerniereErreur, e.DateQuarantaine)).ToList();
    }

    public async Task<int> ObtenirNombreEnAttenteAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalChangementSortantRepository(contexte);
        return await repository.ObtenirNombreEnAttenteAsync(ct);
    }

    public async Task<int> ObtenirNombreEnAttenteAutresComptesAsync(Guid utilisateurConnecte, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalChangementSortantRepository(contexte);
        return await repository.ObtenirNombreEnAttenteAutresComptesAsync(utilisateurConnecte, ct);
    }
}
