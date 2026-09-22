using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'IRecuRepository, en remplacement de ServiceRecus (HTTP) — premier
/// écran (Documents) à avoir besoin d'une lecture des reçus, LocalRecuRepository n'était jusqu'ici composé
/// qu'en interne par ServicePaiementsLocal.</summary>
public sealed class ServiceRecusLocal : IRecuRepository
{
    public async Task<IReadOnlyList<RecuApiDto>> ObtenirRecusAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalRecuRepository(contexte);
        var recus = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return recus.Select(r => new RecuApiDto(
            r.Id, r.NumeroRecu, r.EleveId, r.PaiementId, r.Montant, r.Motif, r.DateEmission,
            r.EmisPar, r.Annule, r.MotifAnnulation)).ToList();
    }
}
