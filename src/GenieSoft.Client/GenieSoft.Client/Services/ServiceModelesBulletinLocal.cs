using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Bulletins;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Regles;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'<see cref="IModelesBulletinRepository"/> (RAPPORT.md §119). Droit :
/// <c>gabarit_bulletin.creer</c> pour toute la gestion des modèles. Règles du Domaine (<see cref="ReglesModeleBulletin"/>,
/// <see cref="GabaritBulletin"/>) : un modèle fourni par GénieSchool ne se modifie jamais, on le duplique ; un modèle déjà utilisé par
/// des bulletins n'est pas modifié sur place mais remplacé par une nouvelle version, pour qu'un ancien bulletin réimprimé reste
/// identique. Chaque changement est consigné dans le journal d'audit, dans la même sauvegarde.</summary>
public sealed class ServiceModelesBulletinLocal : IModelesBulletinRepository
{
    public async Task<Guid> DupliquerAsync(Guid gabaritId, string nom, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.GabaritBulletinCreer, GardeDroits.MessageRefus("dupliquer un modèle de bulletin"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        var source = await ObtenirVisibleAsync(contexte, gabaritId, etablissementId, ct);
        var definition = source.DefinitionTypee
            ?? throw new DomainException("Ce modèle n'a pas de définition lisible : il ne peut pas être dupliqué.");

        ReglesModeleBulletin.Valider(nom, definition, await NomsAsync(contexte, etablissementId, null, ct)).LeverSiInvalide();

        var copie = GabaritBulletin.CreerModele(TexteNormalise.Nettoyer(nom), definition, etablissementId);
        contexte.GabaritsBulletin.Add(copie);
        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Creation, nameof(GabaritBulletin), copie.Id,
            new Dictionary<string, object?> { ["Nom"] = copie.Nom, ["CopieDe"] = source.Nom }, module: ModulesAudit.Academique);
        await contexte.SaveChangesAsync(ct);

        return copie.Id;
    }

    public async Task<Guid> ModifierAsync(Guid gabaritId, string nom, DefinitionModeleBulletin definition, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.GabaritBulletinCreer, GardeDroits.MessageRefus("modifier un modèle de bulletin"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        var modele = await ObtenirVisibleAsync(contexte, gabaritId, etablissementId, ct);
        if (modele.Systeme)
        {
            throw new DomainException("Un modèle fourni par GénieSchool ne se modifie pas : dupliquez-le, puis modifiez la copie.");
        }

        ReglesModeleBulletin.Valider(nom, definition, await NomsAsync(contexte, etablissementId, modele.Famille, ct)).LeverSiInvalide();

        var maintenant = DateTime.UtcNow;
        var ancienNom = modele.Nom;
        var nomPropre = TexteNormalise.Nettoyer(nom);
        Guid enService;
        // Une transaction : le retrait de l'ancien « par défaut » est enregistré AVANT l'ajout du nouveau (voir DefinirParDefautAsync).
        await using var transaction = await contexte.Database.BeginTransactionAsync(ct);
        if (await contexte.Bulletins.AnyAsync(b => b.GabaritBulletinId == modele.Id, ct))
        {
            // Des bulletins l'ont utilisé : ils gardent cette version. La suivante prend sa place (et le statut « par défaut »).
            var etaitParDefaut = modele.ParDefaut;
            if (etaitParDefaut)
            {
                modele.RetirerParDefaut(maintenant);
                await contexte.SaveChangesAsync(ct);
            }

            var suivante = modele.NouvelleVersion(nomPropre, definition, maintenant);
            if (etaitParDefaut)
            {
                suivante.DefinirParDefaut(maintenant);
            }

            contexte.GabaritsBulletin.Add(suivante);
            enService = suivante.Id;
        }
        else
        {
            modele.Modifier(nomPropre, definition, maintenant);
            enService = modele.Id;
        }

        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Modification, nameof(GabaritBulletin), enService,
            new Dictionary<string, object?> { ["Nom"] = nomPropre, ["Version"] = enService == modele.Id ? modele.Version : modele.Version + 1 },
            new Dictionary<string, object?> { ["Nom"] = ancienNom, ["Version"] = modele.Version }, ModulesAudit.Academique);
        await contexte.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return enService;
    }

    public async Task DefinirParDefautAsync(Guid gabaritId, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.GabaritBulletinCreer, GardeDroits.MessageRefus("choisir le modèle de bulletin par défaut"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        var modele = await ObtenirVisibleAsync(contexte, gabaritId, etablissementId, ct);
        var maintenant = DateTime.UtcNow;

        // Jamais deux modèles par défaut en même temps : on retire d'abord celui de l'école, puis on pose le nouveau.
        // Deux enregistrements dans une transaction, pas un seul : l'index unique (un « par défaut » par école) est vérifié ligne à ligne,
        // et dans un enregistrement unique l'ordre des deux écritures n'est pas garanti — le nouveau pouvait passer avant le retrait de
        // l'ancien et être refusé. Le journal de synchronisation reçoit ainsi le retrait avant la pose, dans l'ordre que le serveur attend.
        await using var transaction = await contexte.Database.BeginTransactionAsync(ct);
        var actuels = await contexte.GabaritsBulletin
            .Where(g => g.EtablissementId == etablissementId && g.ParDefaut && g.Id != gabaritId)
            .ToListAsync(ct);
        foreach (var actuel in actuels)
        {
            actuel.RetirerParDefaut(maintenant);
        }

        if (actuels.Count > 0)
        {
            await contexte.SaveChangesAsync(ct);
        }

        modele.DefinirParDefaut(maintenant);
        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Modification, nameof(GabaritBulletin), modele.Id,
            new Dictionary<string, object?> { ["Nom"] = modele.Nom, ["ParDefaut"] = true }, module: ModulesAudit.Academique);
        await contexte.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    public async Task ArchiverAsync(Guid gabaritId, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.GabaritBulletinCreer, GardeDroits.MessageRefus("retirer un modèle de bulletin"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        var modele = await ObtenirVisibleAsync(contexte, gabaritId, etablissementId, ct);

        var niveaux = await contexte.NiveauxClasses
            .Where(n => n.EtablissementId == etablissementId && !n.EstSupprime && n.ModeleBulletinId == modele.Famille)
            .Select(n => n.Nom)
            .ToListAsync(ct);
        if (niveaux.Count > 0)
        {
            throw new DomainException(
                $"Le modèle « {modele.Nom} » est utilisé par {(niveaux.Count == 1 ? "le niveau" : "les niveaux")} {string.Join(", ", niveaux)}. "
                + "Affectez-leur un autre modèle avant de le retirer.");
        }

        modele.Archiver(DateTime.UtcNow);
        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Archivage, nameof(GabaritBulletin), modele.Id, null,
            new Dictionary<string, object?> { ["Nom"] = modele.Nom }, ModulesAudit.Academique);
        await contexte.SaveChangesAsync(ct);
    }

    public async Task AffecterAuNiveauAsync(Guid niveauClasseId, Guid? familleId, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.GabaritBulletinCreer, GardeDroits.MessageRefus("choisir le modèle de bulletin d'un niveau"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        var niveau = await contexte.NiveauxClasses.SingleOrDefaultAsync(n => n.Id == niveauClasseId && n.EtablissementId == etablissementId && !n.EstSupprime, ct)
            ?? throw new DomainException("Niveau introuvable.");

        if (familleId is { } famille)
        {
            var proposes = await contexte.GabaritsBulletin
                .Where(g => (g.EtablissementId == null || g.EtablissementId == etablissementId) && !g.Archive)
                .ToListAsync(ct);
            if (!proposes.Any(g => g.Famille == famille && g.DefinitionTypee is not null))
            {
                throw new DomainException("Ce modèle n'est plus proposé : choisissez-en un autre.");
            }
        }

        var ancien = niveau.ModeleBulletinId;
        niveau.AffecterModeleBulletin(familleId, DateTime.UtcNow);
        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Modification, nameof(NiveauClasse), niveau.Id,
            new Dictionary<string, object?> { ["Nom"] = niveau.Nom, ["ModeleBulletinId"] = familleId },
            new Dictionary<string, object?> { ["Nom"] = niveau.Nom, ["ModeleBulletinId"] = ancien }, ModulesAudit.Academique);
        await contexte.SaveChangesAsync(ct);
    }

    private static async Task<GabaritBulletin> ObtenirVisibleAsync(GenieSoftLocalDbContext contexte, Guid id, Guid etablissementId, CancellationToken ct) =>
        await contexte.GabaritsBulletin.SingleOrDefaultAsync(g => g.Id == id && (g.EtablissementId == null || g.EtablissementId == etablissementId), ct)
        ?? throw new DomainException("Modèle de bulletin introuvable.");

    /// <summary>Noms des modèles de l'école (hors versions archivées et hors la famille modifiée) : le nom doit rester unique.</summary>
    private static async Task<IReadOnlyList<string>> NomsAsync(GenieSoftLocalDbContext contexte, Guid etablissementId, Guid? familleIgnoree, CancellationToken ct)
    {
        var modeles = await contexte.GabaritsBulletin
            .Where(g => (g.EtablissementId == null || g.EtablissementId == etablissementId) && !g.Archive)
            .ToListAsync(ct);
        return modeles.Where(g => familleIgnoree is null || g.Famille != familleIgnoree).Select(g => g.Nom).ToList();
    }
}
