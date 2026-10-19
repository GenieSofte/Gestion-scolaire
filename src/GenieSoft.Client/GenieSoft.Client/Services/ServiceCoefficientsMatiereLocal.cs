using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'ICoefficientMatiereRepository.</summary>
public sealed class ServiceCoefficientsMatiereLocal : ICoefficientMatiereRepository
{
    public async Task<IReadOnlyList<CoefficientMatiereApiDto>> ObtenirCoefficientsAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalCoefficientMatiereRepository(contexte);
        var coefficients = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return coefficients.Select(c => new CoefficientMatiereApiDto(
            c.Id, c.MatiereId, c.NiveauClasseId, c.AnneeScolaireId, c.Coefficient)).ToList();
    }

    public async Task<Guid> CreerCoefficientAsync(CreerCoefficientMatiereApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.CoefficientMatiereCreer, GardeDroits.MessageRefus("créer un coefficient de matière"));

        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalCoefficientMatiereRepository(contexte);

        var existant = await repository.ObtenirParCombinaisonAsync(
            etablissementId, requete.MatiereId, requete.NiveauClasseId, requete.AnneeScolaireId, ct);
        if (existant is not null)
            throw new DomainException("Un coefficient existe déjà pour cette matière, ce niveau et cette année scolaire.");

        var coefficient = new CoefficientMatiere(
            etablissementId, requete.MatiereId, requete.NiveauClasseId, requete.AnneeScolaireId, requete.Coefficient);

        repository.Ajouter(coefficient);
        await contexte.SaveChangesAsync(ct);

        return coefficient.Id;
    }
}
