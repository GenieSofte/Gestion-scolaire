using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'IJournalAuditRepository, en remplacement de ServiceJournalAudit (HTTP).
/// Reproduit exactement la résolution de nom d'ObtenirJournalAuditHandler (Application) : jointure
/// en mémoire sur les utilisateurs de l'établissement, "Utilisateur inconnu" si l'auteur n'est pas retrouvé.</summary>
public sealed class ServiceJournalAuditLocal : IJournalAuditRepository
{
    public async Task<IReadOnlyList<JournalAuditEntreeApiDto>> ObtenirJournalAuditAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var journalRepository = new LocalJournalAuditRepository(contexte);
        var utilisateurRepository = new LocalUtilisateurRepository(contexte);

        var entrees = await journalRepository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);
        var utilisateurs = await utilisateurRepository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);
        var nomsParId = utilisateurs.ToDictionary(u => u.Id, u => u.NomComplet);

        return entrees
            .Select(e => new JournalAuditEntreeApiDto(
                e.Id, e.Horodatage, nomsParId.GetValueOrDefault(e.UtilisateurId, "Utilisateur inconnu"), e.Action, e.Module, e.TypeEntite))
            .ToList();
    }
}
