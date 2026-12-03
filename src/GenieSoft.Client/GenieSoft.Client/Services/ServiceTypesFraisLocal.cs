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

/// <summary>Implémentation locale (SQLite) d'ITypeFraisRepository (Client.Services). Vérification
/// d'unicité et archivage ajoutés le 2026-10-06 (audit dédié à "Assigner des frais") — même
/// raisonnement, mêmes messages que CreerTypeFraisHandler/ArchiverTypeFraisHandler côté serveur.
/// Refonte du 2026-10-15 (RAPPORT.md §100, Phase 1) : droits contrôlés sur le poste, règles du Domaine, audit, renommage, restauration.</summary>
public sealed class ServiceTypesFraisLocal : ITypeFraisRepository
{
    public async Task<IReadOnlyList<TypeFraisApiDto>> ObtenirTypesFraisAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalTypeFraisRepository(contexte);
        var types = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return types.Select(t => new TypeFraisApiDto(t.Id, t.Nom, t.Code, t.Obligatoire, t.Recurrent, t.MontantDefaut, t.Systeme, t.EtablissementId, t.EstSupprime)).ToList();
    }

    private static List<TypeFraisExistant> Actifs(IEnumerable<TypeFrais> types) =>
        types.Where(t => !t.EstSupprime).Select(t => new TypeFraisExistant(t.Id, t.Nom, t.Systeme)).ToList();

    private static async Task<TypeFrais> ObtenirDeLEtablissementAsync(LocalTypeFraisRepository repository, Guid id, Guid etablissementId, CancellationToken ct)
    {
        var type = await repository.ObtenirParIdAsync(id, ct);
        if (type is null || (!type.Systeme && type.EtablissementId != etablissementId))
            throw new DomainException("Type de frais introuvable. Actualisez la liste.");

        return type;
    }

    /// <summary>Crée un type propre à l'établissement : droit <c>type_frais.creer</c>, règles du Domaine (longueur, caractères, doublon sans tenir compte
    /// de la casse ni des accents, au plus 30 types actifs), audit dans la même sauvegarde.</summary>
    public async Task<Guid> CreerTypeFraisAsync(CreerTypeFraisApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.TypeFraisCreer, GardeDroits.MessageRefus("créer un type de frais"));
        GardeDroits.Exiger(CodesPermission.FraisParametrer, GardeDroits.RefusParametrageFrais);

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalTypeFraisRepository(contexte);
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;

        ReglesTypeFrais.Valider(requete.Nom, Actifs(await repository.ObtenirTousAsync(etablissementId, ct))).LeverSiInvalide();

        var nom = TexteNormalise.Nettoyer(requete.Nom);
        var type = new TypeFrais(nom, requete.Code, requete.Obligatoire, requete.Recurrent, requete.MontantDefaut, systeme: false, etablissementId);

        repository.Ajouter(type);
        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Creation, nameof(TypeFrais), type.Id,
            new Dictionary<string, object?> { ["Nom"] = nom }, module: ModulesAudit.Frais);
        await contexte.SaveChangesAsync(ct);

        return type.Id;
    }

    /// <summary>Archive un type propre à l'établissement et RETIRE, dans la même sauvegarde, ses tarifs encore actifs : un tarif ne doit jamais continuer
    /// à s'appliquer à un type disparu des listes. Les échéanciers déjà créés ne changent pas (ils gardent leur type dans l'historique). Chaque tarif
    /// retiré a sa ligne d'audit, montant compris.</summary>
    public async Task ArchiverTypeFraisAsync(Guid id, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.TypeFraisArchiver, GardeDroits.MessageRefus("archiver un type de frais"));
        GardeDroits.Exiger(CodesPermission.FraisParametrer, GardeDroits.RefusParametrageFrais);

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalTypeFraisRepository(contexte);
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;

        var type = await ObtenirDeLEtablissementAsync(repository, id, etablissementId, ct);
        if (type.Systeme)
            throw new DomainException($"« {type.Nom} » est un type de frais fourni par GénieSchool et ne peut pas être archivé.");
        if (type.EstSupprime)
            return;

        var maintenant = DateTime.UtcNow;
        var tarifs = await contexte.GrillesTarifaires
            .Where(g => g.EtablissementId == etablissementId && g.TypeFraisId == id && !g.EstSupprime)
            .ToListAsync(ct);

        if (tarifs.Count > 0)
        {
            var noms = await AuditFrais.ChargerNomsAsync(contexte, etablissementId, ct);
            foreach (var tarif in tarifs)
            {
                JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Archivage, nameof(GrilleTarifaire), tarif.Id, null, AuditFrais.Tarif(tarif, noms), ModulesAudit.Frais);
                tarif.MarquerSupprime(SessionUtilisateur.UtilisateurId, maintenant);
            }
        }

        type.MarquerSupprime(SessionUtilisateur.UtilisateurId, maintenant);
        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Archivage, nameof(TypeFrais), type.Id,
            new Dictionary<string, object?> { ["TarifsRetires"] = tarifs.Count },
            new Dictionary<string, object?> { ["Nom"] = type.Nom }, ModulesAudit.Frais);
        await contexte.SaveChangesAsync(ct);
    }

    /// <summary>Corrige le nom d'un type propre à l'établissement. Droit exigé : <c>type_frais.creer</c> (aucune permission « modifier » n'existe encore).</summary>
    public async Task RenommerTypeFraisAsync(Guid id, string nom, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.TypeFraisCreer, GardeDroits.MessageRefus("renommer un type de frais"));
        GardeDroits.Exiger(CodesPermission.FraisParametrer, GardeDroits.RefusParametrageFrais);

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalTypeFraisRepository(contexte);
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;

        var type = await ObtenirDeLEtablissementAsync(repository, id, etablissementId, ct);
        if (type.Systeme)
            throw new DomainException($"« {type.Nom} » est un type de frais fourni par GénieSchool et ne peut pas être renommé.");
        if (type.EstSupprime)
            throw new DomainException($"« {type.Nom} » est archivé : restaurez-le avant de le renommer.");

        ReglesTypeFrais.Valider(nom, Actifs(await repository.ObtenirTousAsync(etablissementId, ct)), ignorerId: id, creation: false).LeverSiInvalide();

        var propre = TexteNormalise.Nettoyer(nom);
        if (propre == type.Nom)
            return;

        var ancien = type.Nom;
        type.Renommer(propre, DateTime.UtcNow);
        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Modification, nameof(TypeFrais), type.Id,
            new Dictionary<string, object?> { ["Nom"] = propre }, new Dictionary<string, object?> { ["Nom"] = ancien }, ModulesAudit.Frais);
        await contexte.SaveChangesAsync(ct);
    }

    /// <summary>Annule l'archivage d'un type. Refusé si un type équivalent est actif entre-temps (deux « Scolarité » seraient un doublon) ou si le plafond
    /// de types est atteint. Les tarifs retirés avec lui ne reviennent pas : ils se refixent dans l'onglet Tarifs.</summary>
    public async Task RestaurerTypeFraisAsync(Guid id, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.TypeFraisArchiver, GardeDroits.MessageRefus("restaurer un type de frais"));
        GardeDroits.Exiger(CodesPermission.FraisParametrer, GardeDroits.RefusParametrageFrais);

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalTypeFraisRepository(contexte);
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;

        var type = await ObtenirDeLEtablissementAsync(repository, id, etablissementId, ct);
        if (!type.EstSupprime)
            return;

        var verdict = ReglesTypeFrais.Valider(type.Nom, Actifs(await repository.ObtenirTousAsync(etablissementId, ct)), ignorerId: id, creation: true);
        if (!verdict.EstValide)
            throw new DomainException($"« {type.Nom} » ne peut pas être restauré. {verdict.Erreur(ReglesTypeFrais.ChampNom)}");

        type.Restaurer(DateTime.UtcNow);
        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Restauration, nameof(TypeFrais), type.Id,
            new Dictionary<string, object?> { ["Nom"] = type.Nom }, module: ModulesAudit.Frais);
        await contexte.SaveChangesAsync(ct);
    }

    /// <summary>Change le mode de paiement d'un type propre à l'établissement (payé à chaque période / une seule fois par an). Même droit que le
    /// renommage. Aucun tarif ni échéancier n'est touché : un tarif saisi sur une période qui ne convient plus reste visible dans « anciens tarifs ».</summary>
    public async Task DefinirRecurrenceTypeFraisAsync(Guid id, bool recurrent, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.TypeFraisCreer, GardeDroits.MessageRefus("modifier un type de frais"));
        GardeDroits.Exiger(CodesPermission.FraisParametrer, GardeDroits.RefusParametrageFrais);

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalTypeFraisRepository(contexte);

        var type = await ObtenirDeLEtablissementAsync(repository, id, ConfigurationClient.Actuelle.EtablissementId, ct);
        if (type.EstSupprime)
            throw new DomainException($"« {type.Nom} » est archivé : restaurez-le avant de le modifier.");
        if (type.Recurrent == recurrent)
            return;

        type.DefinirRecurrence(recurrent, DateTime.UtcNow);
        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Modification, nameof(TypeFrais), type.Id,
            new Dictionary<string, object?> { ["Recurrent"] = recurrent }, new Dictionary<string, object?> { ["Recurrent"] = !recurrent }, ModulesAudit.Frais);
        await contexte.SaveChangesAsync(ct);
    }

    /// <summary>Finances, Travail 2c : catégorie du type. Obligatoire exige au moins un tarif par niveau (§3.1) ; les élèves déjà inscrits
    /// sont alors facturés dans la même transaction. Repasser en facultatif ne retire aucun frais déjà facturé.</summary>
    public async Task<int> DefinirObligatoireTypeFraisAsync(Guid id, bool obligatoire, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.TypeFraisCreer, GardeDroits.MessageRefus("modifier un type de frais"));
        GardeDroits.Exiger(CodesPermission.FraisParametrer, GardeDroits.RefusParametrageFrais);

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        var type = await ObtenirDeLEtablissementAsync(new LocalTypeFraisRepository(contexte), id, etablissementId, ct);
        if (type.EstSupprime)
            throw new DomainException($"« {type.Nom} » est archivé : restaurez-le avant de le modifier.");
        if (type.Obligatoire == obligatoire)
            return 0;

        type.DefinirObligatoire(obligatoire, DateTime.UtcNow);
        var tarifs = await contexte.GrillesTarifaires.AsNoTracking()
            .Where(g => g.EtablissementId == etablissementId && g.TypeFraisId == id && !g.EstSupprime).ToListAsync(ct);
        if (FacturationAutomatique.MotifObligatoireSansTarif(type, tarifs) is { } motif)
            throw new DomainException(motif);

        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Modification, nameof(TypeFrais), type.Id,
            new Dictionary<string, object?> { ["Obligatoire"] = obligatoire }, new Dictionary<string, object?> { ["Obligatoire"] = !obligatoire }, ModulesAudit.Frais);
        await using var transaction = await contexte.Database.BeginTransactionAsync(ct);
        await contexte.SaveChangesAsync(ct);
        var factures = obligatoire ? (await FacturationAutomatiqueLocale.RattraperAsync(contexte, etablissementId, "frais rendu obligatoire", ct)).Count : 0;
        await contexte.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return factures;
    }
}
