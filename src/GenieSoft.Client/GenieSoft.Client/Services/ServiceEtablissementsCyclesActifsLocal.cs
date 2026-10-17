using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'IEtablissementCycleActifRepository (Client.Services).
/// Aucune contrepartie HTTP pour l'instant (voir IEtablissementCycleActifRepository) : seule
/// cette version locale existe tant que le collègue n'a pas construit d'écran dessus.</summary>
public sealed class ServiceEtablissementsCyclesActifsLocal : IEtablissementCycleActifRepository
{
    public async Task<IReadOnlyList<EtablissementCycleActifApiDto>> ObtenirCyclesActifsAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalEtablissementCycleActifRepository(contexte);
        var cycles = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return cycles.Select(c => new EtablissementCycleActifApiDto(c.Id, (CycleApi)c.Cycle, c.DateActivation)).ToList();
    }

    /// <summary>Active un cycle pour l'établissement du poste courant. Idempotent : si le cycle
    /// est déjà actif, renvoie l'identifiant existant sans créer de doublon (clé composite
    /// établissement+cycle, cf. IEtablissementCycleActifRepository.ObtenirParCycleAsync).</summary>
    public async Task<Guid> ActiverCycleAsync(ActiverCycleApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.EtablissementCycleCreer,
            "Seul un administrateur peut activer un cycle. Demandez-lui de le faire.");

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalEtablissementCycleActifRepository(contexte);
        var cycle = (Cycle)requete.Cycle;

        var existant = await repository.ObtenirParCycleAsync(ConfigurationClient.Actuelle.EtablissementId, cycle, ct);
        if (existant is not null)
            return existant.Id;

        var cycleActif = new EtablissementCycleActif(ConfigurationClient.Actuelle.EtablissementId, cycle, DateTime.UtcNow);

        repository.Ajouter(cycleActif);
        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.ActivationCycle, nameof(EtablissementCycleActif), cycleActif.Id,
            new Dictionary<string, object?> { ["Cycle"] = cycle.ToString() });
        await contexte.SaveChangesAsync(ct);

        return cycleActif.Id;
    }
}
