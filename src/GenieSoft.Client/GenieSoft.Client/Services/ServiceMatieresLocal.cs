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

/// <summary>Implémentation locale (SQLite) d'IMatiereRepository, en remplacement de ServiceMatieres (HTTP).</summary>
public sealed class ServiceMatieresLocal : IMatiereRepository
{
    public async Task<IReadOnlyList<MatiereApiDto>> ObtenirMatieresAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalMatiereRepository(contexte);
        var matieres = await repository.ObtenirToutesAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return matieres.Select(m => new MatiereApiDto(m.Id, m.Nom, m.Code, m.EstSupprime, m.OrdreBulletin, m.GroupeBulletin, m.Nature)).ToList();
    }

    public async Task<Guid> CreerMatiereAsync(CreerMatiereApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.MatiereCreer, GardeDroits.MessageRefus("créer une matière"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalMatiereRepository(contexte);
        var matiere = new Matiere(ConfigurationClient.Actuelle.EtablissementId, requete.Nom, requete.Code);

        repository.Ajouter(matiere);
        await contexte.SaveChangesAsync(ct);

        return matiere.Id;
    }

    public async Task ModifierMatiereAsync(Guid matiereId, ModifierMatiereApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.MatiereModifier, GardeDroits.MessageRefus("modifier une matière"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalMatiereRepository(contexte);
        var matiere = await repository.ObtenirParIdAsync(matiereId, ConfigurationClient.Actuelle.EtablissementId, ct)
            ?? throw new DomainException("Matière introuvable.");

        matiere.Modifier(requete.Nom, requete.Code, DateTime.UtcNow);
        if (requete.Presentation is { } presentation)
            matiere.DefinirPresentationBulletin(presentation.Ordre, presentation.Groupe, presentation.Nature, DateTime.UtcNow);
        await contexte.SaveChangesAsync(ct);
    }

    public async Task ArchiverMatiereAsync(Guid matiereId, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.MatiereArchiver, GardeDroits.MessageRefus("archiver une matière"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalMatiereRepository(contexte);
        var matiere = await repository.ObtenirParIdAsync(matiereId, ConfigurationClient.Actuelle.EtablissementId, ct)
            ?? throw new DomainException("Matière introuvable.");

        matiere.MarquerSupprime(SessionUtilisateur.UtilisateurId, DateTime.UtcNow);
        await contexte.SaveChangesAsync(ct);
    }

    /// <summary>Annule l'archivage d'une matière (Point 10.1 de l'audit, mécanisme transverse
    /// Archiver/Réactiver) — même permission que l'archivage (CodesPermission.MatiereArchiver) :
    /// aucun rôle ne détient de permission "reactiver" séparée.</summary>
    public async Task ReactiverMatiereAsync(Guid matiereId, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.MatiereArchiver, GardeDroits.MessageRefus("réactiver une matière"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalMatiereRepository(contexte);
        var matiere = await repository.ObtenirParIdAsync(matiereId, ConfigurationClient.Actuelle.EtablissementId, ct)
            ?? throw new DomainException("Matière introuvable.");

        matiere.Restaurer(DateTime.UtcNow);
        await contexte.SaveChangesAsync(ct);
    }
}
