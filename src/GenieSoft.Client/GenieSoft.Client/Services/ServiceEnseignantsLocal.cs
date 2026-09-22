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

/// <summary>Implémentation locale (SQLite) d'IEnseignantRepository, en remplacement de ServiceEnseignants (HTTP).</summary>
public sealed class ServiceEnseignantsLocal : IEnseignantRepository
{
    public async Task<IReadOnlyList<EnseignantApiDto>> ObtenirEnseignantsAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalEnseignantRepository(contexte);
        var enseignants = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return enseignants.Select(e => new EnseignantApiDto(
            e.Id, e.Prenom, e.Nom, e.StatutEnseignantId, e.Actif,
            e.CodeEnseignant, e.Sexe, e.Telephone, e.Qualification, e.Specialite)).ToList();
    }

    public async Task<Guid> CreerEnseignantAsync(CreerEnseignantApiRequest requete, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalEnseignantRepository(contexte);
        var enseignant = new Enseignant(
            ConfigurationClient.Actuelle.EtablissementId,
            requete.Prenom, requete.Nom, requete.StatutEnseignantId,
            requete.CodeEnseignant, requete.Sexe, requete.Telephone, requete.Qualification, requete.Specialite);

        repository.Ajouter(enseignant);
        await contexte.SaveChangesAsync(ct);

        return enseignant.Id;
    }

    public async Task ModifierEnseignantAsync(Guid enseignantId, ModifierEnseignantApiRequest requete, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalEnseignantRepository(contexte);
        var enseignant = await repository.ObtenirParIdAsync(enseignantId, ConfigurationClient.Actuelle.EtablissementId, ct)
            ?? throw new DomainException("Enseignant introuvable.");

        enseignant.Modifier(
            requete.Prenom, requete.Nom, requete.StatutEnseignantId, requete.Sexe,
            requete.Telephone, requete.Qualification, requete.Specialite, DateTime.UtcNow);
        await contexte.SaveChangesAsync(ct);
    }

    public async Task ChangerStatutActifEnseignantAsync(Guid enseignantId, bool actif, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalEnseignantRepository(contexte);
        var enseignant = await repository.ObtenirParIdAsync(enseignantId, ConfigurationClient.Actuelle.EtablissementId, ct)
            ?? throw new DomainException("Enseignant introuvable.");

        if (actif) enseignant.Activer(DateTime.UtcNow);
        else enseignant.Desactiver(DateTime.UtcNow);
        await contexte.SaveChangesAsync(ct);
    }
}
