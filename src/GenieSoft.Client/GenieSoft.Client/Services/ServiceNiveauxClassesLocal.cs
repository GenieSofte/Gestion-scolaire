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

/// <summary>Implémentation locale (SQLite) d'INiveauClasseRepository, en remplacement de ServiceNiveauxClasses (HTTP).</summary>
public sealed class ServiceNiveauxClassesLocal : INiveauClasseRepository
{
    public async Task<IReadOnlyList<NiveauClasseApiDto>> ObtenirNiveauxClassesAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalNiveauClasseRepository(contexte);
        var niveaux = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return niveaux.Select(n => new NiveauClasseApiDto(n.Id, n.Nom, (CycleApi)n.Cycle, (TypeExamenApi?)n.TypeExamenAssocie)).ToList();
    }

    public async Task<Guid> CreerNiveauClasseAsync(CreerNiveauClasseApiRequest requete, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalNiveauClasseRepository(contexte);
        var niveau = new NiveauClasse(ConfigurationClient.Actuelle.EtablissementId, requete.Nom, (Cycle)requete.Cycle, (TypeExamen?)requete.TypeExamenAssocie);

        repository.Ajouter(niveau);
        await contexte.SaveChangesAsync(ct);

        return niveau.Id;
    }

    public async Task ModifierNiveauClasseAsync(Guid niveauClasseId, ModifierNiveauClasseApiRequest requete, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalNiveauClasseRepository(contexte);
        var niveau = await repository.ObtenirParIdAsync(niveauClasseId, ConfigurationClient.Actuelle.EtablissementId, ct)
            ?? throw new DomainException("Niveau de classe introuvable.");

        niveau.Modifier(requete.Nom, (TypeExamen?)requete.TypeExamenAssocie, DateTime.UtcNow);
        await contexte.SaveChangesAsync(ct);
    }

    public async Task ArchiverNiveauClasseAsync(Guid niveauClasseId, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalNiveauClasseRepository(contexte);
        var niveau = await repository.ObtenirParIdAsync(niveauClasseId, ConfigurationClient.Actuelle.EtablissementId, ct)
            ?? throw new DomainException("Niveau de classe introuvable.");

        niveau.MarquerSupprime(SessionUtilisateur.UtilisateurId, DateTime.UtcNow);
        await contexte.SaveChangesAsync(ct);
    }
}
