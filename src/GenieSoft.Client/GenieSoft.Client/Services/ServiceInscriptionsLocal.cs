using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'IInscriptionRepository, en remplacement de ServiceInscriptions (HTTP).</summary>
public sealed class ServiceInscriptionsLocal : IInscriptionRepository
{
    public async Task<IReadOnlyList<InscriptionApiDto>> ObtenirInscriptionsAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalInscriptionRepository(contexte);
        var inscriptions = await repository.ObtenirToutesAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return inscriptions.Select(i => new InscriptionApiDto(
            i.Id, i.EleveId, i.AnneeScolaireId, i.ClasseId, (TypeInscriptionApi)i.TypeInscription, (StatutInscriptionApi)i.StatutInscription,
            i.DateCreation)).ToList();
    }

    public async Task<Guid> CreerInscriptionAsync(CreerInscriptionApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.InscriptionCreer, GardeDroits.MessageRefus("créer une inscription"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalInscriptionRepository(contexte);

        if (await repository.ExisteInscriptionPourAnneeAsync(requete.EleveId, requete.AnneeScolaireId, ConfigurationClient.Actuelle.EtablissementId, ct))
            throw new DomainException("Cet élève a déjà une inscription pour cette année scolaire.");

        var inscription = new Inscription(
            ConfigurationClient.Actuelle.EtablissementId,
            requete.EleveId, requete.AnneeScolaireId, requete.ClasseId, (TypeInscription)requete.TypeInscription);

        repository.Ajouter(inscription);
        await contexte.SaveChangesAsync(ct);

        return inscription.Id;
    }
}
