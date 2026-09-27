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

/// <summary>Implémentation locale (SQLite) d'IFiliereRepository (Client.Services).</summary>
public sealed class ServiceFilieresLocal : IFiliereRepository
{
    public async Task<IReadOnlyList<FiliereApiDto>> ObtenirFilieresAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalFiliereRepository(contexte);
        var filieres = await repository.ObtenirToutesAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return filieres.Select(f => new FiliereApiDto(f.Id, f.Nom, f.TypeFiliereId)).ToList();
    }

    public async Task<Guid> CreerFiliereAsync(CreerFiliereApiRequest requete, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;

        var typeFiliere = await new LocalTypeFiliereRepository(contexte).ObtenirParIdAsync(requete.TypeFiliereId, ct);
        if (typeFiliere is null || (!typeFiliere.Systeme && typeFiliere.EtablissementId != etablissementId))
            throw new DomainException("Type de filière introuvable.");

        var repository = new LocalFiliereRepository(contexte);
        var filiere = new Filiere(etablissementId, requete.Nom, requete.TypeFiliereId);

        repository.Ajouter(filiere);
        await contexte.SaveChangesAsync(ct);

        return filiere.Id;
    }

    public async Task ModifierFiliereAsync(Guid filiereId, ModifierFiliereApiRequest requete, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalFiliereRepository(contexte);
        var filiere = await repository.ObtenirParIdAsync(filiereId, ConfigurationClient.Actuelle.EtablissementId, ct)
            ?? throw new DomainException("Filière introuvable.");

        filiere.Modifier(requete.Nom, DateTime.UtcNow);
        await contexte.SaveChangesAsync(ct);
    }

    public async Task ArchiverFiliereAsync(Guid filiereId, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalFiliereRepository(contexte);
        var filiere = await repository.ObtenirParIdAsync(filiereId, ConfigurationClient.Actuelle.EtablissementId, ct)
            ?? throw new DomainException("Filière introuvable.");

        filiere.MarquerSupprime(SessionUtilisateur.UtilisateurId, DateTime.UtcNow);
        await contexte.SaveChangesAsync(ct);
    }
}
