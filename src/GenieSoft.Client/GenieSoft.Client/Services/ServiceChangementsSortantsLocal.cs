using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Common;
using Microsoft.EntityFrameworkCore;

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

    public async Task<int> RenvoyerAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct)
    {
        if (ids.Count == 0) return 0;
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var lignes = await contexte.ChangementsSortants.Where(c => ids.Contains(c.Id) && c.EnQuarantaine && !c.EstEnvoye).ToListAsync(ct);
        if (lignes.Count == 0) return 0;
        foreach (var ligne in lignes) ligne.RemettreEnFile();
        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.RenvoiQuarantaine, "ChangementSortant", null, new Dictionary<string, object?>
        {
            ["Nombre"] = lignes.Count,
            ["ParTable"] = lignes.GroupBy(l => l.NomTable).ToDictionary(g => g.Key, g => g.Count()),
        });
        await contexte.SaveChangesAsync(ct);
        return lignes.Count;
    }

    public async Task<int> ObtenirNombreEnAttenteAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalChangementSortantRepository(contexte);
        return await repository.ObtenirNombreEnAttenteAsync(ct);
    }

    public async Task<DateTime?> ObtenirPlusAncienEnAttenteAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        return await new LocalChangementSortantRepository(contexte).ObtenirPlusAncienEnAttenteAsync(ct);
    }

    public async Task<int> ObtenirNombreEnAttenteAutresComptesAsync(Guid utilisateurConnecte, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalChangementSortantRepository(contexte);
        return await repository.ObtenirNombreEnAttenteAutresComptesAsync(utilisateurConnecte, ct);
    }
}
