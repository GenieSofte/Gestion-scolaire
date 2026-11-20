using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Regles;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Services;

/// <summary>Une pièce du dossier telle que la liste Paramètres › Pièces du dossier : <paramref name="Utilisations"/> = élèves pour qui elle est fournie.</summary>
public sealed record PieceDossier(Guid Id, string Nom, bool Obligatoire, bool Systeme, int Utilisations);

/// <summary>La liste des pièces que l'école demande aux familles (RAPPORT.md §159).</summary>
public interface IServicePiecesDossier
{
    Task<IReadOnlyList<PieceDossier>> ObtenirAsync(CancellationToken ct);
    Task AjouterAsync(string nom, bool obligatoire, CancellationToken ct);
    Task ModifierAsync(Guid id, string nom, bool obligatoire, CancellationToken ct);

    /// <summary>Retire la pièce de la liste : les pièces déjà enregistrées pour des élèves restent dans la base (rien ne se perd).</summary>
    Task RetirerAsync(Guid id, CancellationToken ct);
}

/// <summary>Implémentation locale (SQLite) : écrit sur le poste, la synchronisation pousse au serveur (droit type_document.creer).</summary>
public sealed class ServicePiecesDossierLocal : IServicePiecesDossier
{
    private static Guid Etablissement => ConfigurationClient.Actuelle.EtablissementId;

    public async Task<IReadOnlyList<PieceDossier>> ObtenirAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissementId = Etablissement;
        var types = await contexte.TypesDocument.AsNoTracking()
            .Where(t => !t.EstSupprime && (t.EtablissementId == null || t.EtablissementId == etablissementId)).ToListAsync(ct);
        var utilisations = await contexte.DocumentsEleve.AsNoTracking()
            .Where(d => d.EtablissementId == etablissementId && !d.EstSupprime && d.Fourni)
            .GroupBy(d => d.TypeDocumentId).Select(g => new { g.Key, Nombre = g.Count() }).ToDictionaryAsync(g => g.Key, g => g.Nombre, ct);

        return types
            .OrderByDescending(t => t.Obligatoire).ThenBy(t => t.Nom, StringComparer.CurrentCultureIgnoreCase)
            .Select(t => new PieceDossier(t.Id, t.Nom, t.Obligatoire, t.Systeme, utilisations.GetValueOrDefault(t.Id)))
            .ToList();
    }

    public async Task AjouterAsync(string nom, bool obligatoire, CancellationToken ct)
    {
        Exiger("ajouter une pièce du dossier");
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var propre = TexteNormalise.Nettoyer(nom);
        await VerifierNomLibreAsync(contexte, propre, null, ct);

        var type = new TypeDocument(propre, obligatoire, systeme: false, Etablissement);
        contexte.TypesDocument.Add(type);
        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Creation, nameof(TypeDocument), type.Id,
            new Dictionary<string, object?> { ["nom"] = propre, ["obligatoire"] = obligatoire }, module: ModulesAudit.Academique);
        await contexte.SaveChangesAsync(ct);
    }

    public async Task ModifierAsync(Guid id, string nom, bool obligatoire, CancellationToken ct)
    {
        Exiger("modifier une pièce du dossier");
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var type = await TrouverAsync(contexte, id, ct);
        var propre = TexteNormalise.Nettoyer(nom);
        await VerifierNomLibreAsync(contexte, propre, id, ct);

        var avant = new Dictionary<string, object?> { ["nom"] = type.Nom, ["obligatoire"] = type.Obligatoire };
        type.Modifier(propre, obligatoire, DateTime.UtcNow);
        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Modification, nameof(TypeDocument), type.Id,
            new Dictionary<string, object?> { ["nom"] = propre, ["obligatoire"] = obligatoire }, avant, ModulesAudit.Academique);
        await contexte.SaveChangesAsync(ct);
    }

    public async Task RetirerAsync(Guid id, CancellationToken ct)
    {
        Exiger("retirer une pièce du dossier");
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var type = await TrouverAsync(contexte, id, ct);
        if (type.Systeme)
            throw new DomainException($"« {type.Nom} » est une pièce fournie par GénieSchool et ne peut pas être retirée.");

        type.MarquerSupprime(SessionUtilisateur.UtilisateurId, DateTime.UtcNow);
        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Archivage, nameof(TypeDocument), type.Id,
            new Dictionary<string, object?> { ["nom"] = type.Nom }, module: ModulesAudit.Academique);
        await contexte.SaveChangesAsync(ct);
    }

    private static void Exiger(string action) => GardeDroits.Exiger(CodesPermission.TypeDocumentCreer, GardeDroits.MessageRefus(action));

    private static async Task<TypeDocument> TrouverAsync(GenieSoftLocalDbContext contexte, Guid id, CancellationToken ct)
    {
        var type = await contexte.TypesDocument.FirstOrDefaultAsync(t => t.Id == id && !t.EstSupprime, ct);
        if (type is null || (!type.Systeme && type.EtablissementId != Etablissement))
            throw new DomainException("Cette pièce n'existe plus dans la liste de l'école.");
        return type;
    }

    /// <summary>Deux pièces du même nom (casse et espaces ignorés), y compris face aux pièces de GénieSchool, sèmeraient le doute au guichet.</summary>
    private static async Task VerifierNomLibreAsync(GenieSoftLocalDbContext contexte, string nom, Guid? sauf, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(nom))
            throw new DomainException("Donnez un nom à la pièce.");
        var etablissementId = Etablissement;
        var noms = await contexte.TypesDocument.AsNoTracking()
            .Where(t => !t.EstSupprime && t.Id != sauf && (t.EtablissementId == null || t.EtablissementId == etablissementId))
            .Select(t => t.Nom).ToListAsync(ct);
        if (noms.Any(n => string.Equals(TexteNormalise.Nettoyer(n), nom, StringComparison.CurrentCultureIgnoreCase)))
            throw new DomainException($"La pièce « {nom} » existe déjà dans la liste.");
    }
}
