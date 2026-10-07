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

/// <summary>Implémentation locale (SQLite) d'ITypeFraisRepository (Client.Services). Vérification
/// d'unicité et archivage ajoutés le 2026-10-06 (audit dédié à "Assigner des frais") — même
/// raisonnement, mêmes messages que CreerTypeFraisHandler/ArchiverTypeFraisHandler côté serveur.</summary>
public sealed class ServiceTypesFraisLocal : ITypeFraisRepository
{
    public async Task<IReadOnlyList<TypeFraisApiDto>> ObtenirTypesFraisAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalTypeFraisRepository(contexte);
        var types = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return types.Select(t => new TypeFraisApiDto(t.Id, t.Nom, t.Code, t.Obligatoire, t.Recurrent, t.MontantDefaut, t.Systeme, t.EtablissementId, t.EstSupprime)).ToList();
    }

    public async Task<Guid> CreerTypeFraisAsync(CreerTypeFraisApiRequest requete, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalTypeFraisRepository(contexte);
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;

        var existants = await repository.ObtenirTousAsync(etablissementId, ct);
        var nomNormalise = NormaliserNom(requete.Nom);
        if (existants.Any(t => !t.EstSupprime && NormaliserNom(t.Nom) == nomNormalise))
            throw new DomainException($"Un type de frais nommé « {requete.Nom.Trim()} » existe déjà.");

        var type = new TypeFrais(
            requete.Nom, requete.Code, requete.Obligatoire, requete.Recurrent, requete.MontantDefaut,
            systeme: false, etablissementId);

        repository.Ajouter(type);
        await contexte.SaveChangesAsync(ct);

        return type.Id;
    }

    public async Task ArchiverTypeFraisAsync(Guid id, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalTypeFraisRepository(contexte);
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;

        var type = await repository.ObtenirParIdAsync(id, ct);
        if (type is null || (!type.Systeme && type.EtablissementId != etablissementId))
            throw new DomainException("Type de frais introuvable.");
        if (type.Systeme)
            throw new DomainException($"« {type.Nom} » est un type de frais fourni par GénieSoft et ne peut pas être archivé.");

        type.MarquerSupprime(SessionUtilisateur.UtilisateurId, DateTime.UtcNow);
        await contexte.SaveChangesAsync(ct);
    }

    private static string NormaliserNom(string nom) => string.Join(' ', nom.Split(' ', StringSplitOptions.RemoveEmptyEntries)).ToUpperInvariant();
}
