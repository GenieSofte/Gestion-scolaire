using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Entities;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'IEleveTuteurRepository.</summary>
public sealed class ServiceElevesTuteursLocal : IEleveTuteurRepository
{
    public async Task<IReadOnlyList<EleveTuteurApiDto>> ObtenirElevesTuteursAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalEleveTuteurRepository(contexte);
        var relations = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return relations.Select(r => new EleveTuteurApiDto(
            r.Id, r.EleveId, r.TuteurId, r.ContactUrgence, r.OrdrePriorite)).ToList();
    }

    public async Task<Guid> CreerEleveTuteurAsync(CreerEleveTuteurApiRequest requete, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalEleveTuteurRepository(contexte);
        var relation = new EleveTuteur(
            ConfigurationClient.Actuelle.EtablissementId,
            requete.EleveId, requete.TuteurId, requete.ContactUrgence, requete.OrdrePriorite);

        repository.Ajouter(relation);
        await contexte.SaveChangesAsync(ct);

        return relation.Id;
    }
}
