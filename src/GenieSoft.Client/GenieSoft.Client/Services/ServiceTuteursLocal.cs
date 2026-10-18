using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Entities;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'ITuteurRepository.</summary>
public sealed class ServiceTuteursLocal : ITuteurRepository
{
    public async Task<IReadOnlyList<TuteurApiDto>> ObtenirTuteursAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalTuteurRepository(contexte);
        var tuteurs = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return tuteurs.Select(t => new TuteurApiDto(
            t.Id, t.Prenom, t.Nom, t.LienParente, t.TelephonePrincipal, t.TelephoneSecondaire, t.EstPayeur)).ToList();
    }

    public async Task<Guid> CreerTuteurAsync(CreerTuteurApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.TuteurCreer, GardeDroits.MessageRefus("ajouter un tuteur"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalTuteurRepository(contexte);
        var tuteur = new Tuteur(
            ConfigurationClient.Actuelle.EtablissementId,
            requete.Prenom, requete.Nom, requete.TelephonePrincipal, requete.LienParente, requete.TelephoneSecondaire, requete.EstPayeur);

        repository.Ajouter(tuteur);
        await contexte.SaveChangesAsync(ct);

        return tuteur.Id;
    }
}
