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
        GardeDroits.Exiger(CodesPermission.EleveTuteurCreer, GardeDroits.MessageRefus("lier un tuteur à un élève"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalEleveTuteurRepository(contexte);

        // Un même tuteur ne se lie qu'une fois à un même élève (RAPPORT.md §106) : « Lier un tuteur existant » rend le doublon possible.
        var existe = (await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct))
            .Any(r => r.EleveId == requete.EleveId && r.TuteurId == requete.TuteurId);
        if (existe)
        {
            throw new GenieSoft.Domain.Exceptions.DomainException("Ce tuteur est déjà lié à cet élève.");
        }

        var relation = new EleveTuteur(
            ConfigurationClient.Actuelle.EtablissementId,
            requete.EleveId, requete.TuteurId, requete.ContactUrgence, requete.OrdrePriorite);

        repository.Ajouter(relation);
        await contexte.SaveChangesAsync(ct);

        return relation.Id;
    }
}
