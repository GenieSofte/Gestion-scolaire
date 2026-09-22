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

/// <summary>Implémentation locale (SQLite) d'ITypeEvaluationRepository.</summary>
public sealed class ServiceTypesEvaluationLocal : ITypeEvaluationRepository
{
    public async Task<IReadOnlyList<TypeEvaluationApiDto>> ObtenirTypesEvaluationAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalTypeEvaluationRepository(contexte);
        var types = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return types.Select(t => new TypeEvaluationApiDto(t.Id, t.Code, t.Libelle, t.Systeme)).ToList();
    }

    public async Task<Guid> CreerTypeEvaluationAsync(CreerTypeEvaluationApiRequest requete, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalTypeEvaluationRepository(contexte);
        var type = new TypeEvaluation(requete.Code, requete.Libelle, systeme: false, ConfigurationClient.Actuelle.EtablissementId);

        repository.Ajouter(type);
        await contexte.SaveChangesAsync(ct);

        return type.Id;
    }

    public async Task ModifierTypeEvaluationAsync(Guid typeEvaluationId, ModifierTypeEvaluationApiRequest requete, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalTypeEvaluationRepository(contexte);
        var type = await repository.ObtenirParIdAsync(typeEvaluationId, ct);
        if (type is null || type.EtablissementId != ConfigurationClient.Actuelle.EtablissementId)
            throw new DomainException("Type d'évaluation introuvable.");

        type.Modifier(requete.Code, requete.Libelle, DateTime.UtcNow);
        await contexte.SaveChangesAsync(ct);
    }

    public async Task ArchiverTypeEvaluationAsync(Guid typeEvaluationId, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalTypeEvaluationRepository(contexte);
        var type = await repository.ObtenirParIdAsync(typeEvaluationId, ct);
        if (type is null || type.EtablissementId != ConfigurationClient.Actuelle.EtablissementId)
            throw new DomainException("Type d'évaluation introuvable.");

        type.MarquerSupprime(SessionUtilisateur.UtilisateurId, DateTime.UtcNow);
        await contexte.SaveChangesAsync(ct);
    }
}
