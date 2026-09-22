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

/// <summary>Implémentation locale (SQLite) d'IAnneeScolaireRepository, en remplacement de ServiceAnneesScolaires (HTTP).</summary>
public sealed class ServiceAnneesScolairesLocal : IAnneeScolaireRepository
{
    public async Task<IReadOnlyList<AnneeScolaireApiDto>> ObtenirAnneesScolairesAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalAnneeScolaireRepository(contexte);
        var annees = await repository.ObtenirToutesAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return annees.Select(a => new AnneeScolaireApiDto(a.Id, a.Libelle, a.DateDebut, a.DateFin)).ToList();
    }

    public async Task<Guid> CreerAnneeScolaireAsync(CreerAnneeScolaireApiRequest requete, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalAnneeScolaireRepository(contexte);
        var annee = new AnneeScolaire(ConfigurationClient.Actuelle.EtablissementId, requete.Libelle, requete.DateDebut, requete.DateFin);

        repository.Ajouter(annee);
        await contexte.SaveChangesAsync(ct);

        return annee.Id;
    }

    public async Task ModifierAnneeScolaireAsync(Guid anneeScolaireId, ModifierAnneeScolaireApiRequest requete, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalAnneeScolaireRepository(contexte);
        var annee = await repository.ObtenirParIdAsync(anneeScolaireId, ConfigurationClient.Actuelle.EtablissementId, ct)
            ?? throw new DomainException("Année scolaire introuvable.");

        annee.Modifier(requete.Libelle, requete.DateDebut, requete.DateFin, DateTime.UtcNow);
        await contexte.SaveChangesAsync(ct);
    }

    public async Task ArchiverAnneeScolaireAsync(Guid anneeScolaireId, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalAnneeScolaireRepository(contexte);
        var annee = await repository.ObtenirParIdAsync(anneeScolaireId, ConfigurationClient.Actuelle.EtablissementId, ct)
            ?? throw new DomainException("Année scolaire introuvable.");

        annee.MarquerSupprime(SessionUtilisateur.UtilisateurId, DateTime.UtcNow);
        await contexte.SaveChangesAsync(ct);
    }
}
