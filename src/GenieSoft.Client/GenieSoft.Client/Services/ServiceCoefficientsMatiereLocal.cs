using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Entities;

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
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalCoefficientMatiereRepository(contexte);
        var coefficient = new CoefficientMatiere(
            ConfigurationClient.Actuelle.EtablissementId,
            requete.MatiereId, requete.NiveauClasseId, requete.AnneeScolaireId, requete.Coefficient);

        repository.Ajouter(coefficient);
        await contexte.SaveChangesAsync(ct);

        return coefficient.Id;
    }
}
