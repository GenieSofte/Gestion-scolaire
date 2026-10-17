using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Regles;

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

        GardeDroits.Exiger(CodesPermission.FiliereCreer, GardeDroits.MessageRefus("créer une filière"));

        var typeFiliere = await new LocalTypeFiliereRepository(contexte).ObtenirParIdAsync(requete.TypeFiliereId, ct);
        if (typeFiliere is null || (!typeFiliere.Systeme && typeFiliere.EtablissementId != etablissementId))
            throw new DomainException("Type de filière introuvable.");

        var repository = new LocalFiliereRepository(contexte);
        ReglesFiliere.ValiderFiliere(requete.Nom, requete.TypeFiliereId,
            (await repository.ObtenirToutesAsync(etablissementId, ct)).Select(f => new FiliereExistante(f.Id, f.Nom, f.TypeFiliereId)).ToList()).LeverSiInvalide();

        var nom = TexteNormalise.Nettoyer(requete.Nom);
        var filiere = new Filiere(etablissementId, nom, requete.TypeFiliereId);

        repository.Ajouter(filiere);
        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Creation, nameof(Filiere), filiere.Id,
            new Dictionary<string, object?> { ["Nom"] = nom, ["Type"] = typeFiliere.Code }, module: ModulesAudit.Academique);
        await contexte.SaveChangesAsync(ct);

        return filiere.Id;
    }

    public async Task ModifierFiliereAsync(Guid filiereId, ModifierFiliereApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.FiliereModifier, GardeDroits.MessageRefus("modifier une filière"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalFiliereRepository(contexte);
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        var filiere = await repository.ObtenirParIdAsync(filiereId, etablissementId, ct)
            ?? throw new DomainException("Filière introuvable.");

        ReglesFiliere.ValiderFiliere(requete.Nom, filiere.TypeFiliereId,
            (await repository.ObtenirToutesAsync(etablissementId, ct)).Select(f => new FiliereExistante(f.Id, f.Nom, f.TypeFiliereId)).ToList(),
            ignorerId: filiereId).LeverSiInvalide();

        var anciennes = new Dictionary<string, object?> { ["Nom"] = filiere.Nom };
        var nom = TexteNormalise.Nettoyer(requete.Nom);
        filiere.Modifier(nom, DateTime.UtcNow);
        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Modification, nameof(Filiere), filiere.Id,
            new Dictionary<string, object?> { ["Nom"] = nom }, anciennes, ModulesAudit.Academique);
        await contexte.SaveChangesAsync(ct);
    }

    public async Task ArchiverFiliereAsync(Guid filiereId, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.FiliereArchiver, GardeDroits.MessageRefus("archiver une filière"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalFiliereRepository(contexte);
        var filiere = await repository.ObtenirParIdAsync(filiereId, ConfigurationClient.Actuelle.EtablissementId, ct)
            ?? throw new DomainException("Filière introuvable.");

        var dependants = await ServiceDependantsLocal.FiliereAsync(contexte, filiereId, ct);
        if (dependants.EstBloquant)
            throw new DomainException(dependants.MessageFiliere(filiere.Nom));

        filiere.MarquerSupprime(SessionUtilisateur.UtilisateurId, DateTime.UtcNow);
        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Archivage, nameof(Filiere), filiere.Id, null,
            new Dictionary<string, object?> { ["Nom"] = filiere.Nom }, ModulesAudit.Academique);
        await contexte.SaveChangesAsync(ct);
    }
}
