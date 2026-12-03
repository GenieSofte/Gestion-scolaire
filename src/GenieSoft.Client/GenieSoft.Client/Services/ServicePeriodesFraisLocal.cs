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

/// <summary>Implémentation locale (SQLite) d'IPeriodeFraisRepository (Client.Services).
/// Vérification d'unicité et archivage ajoutés le 2026-10-06, même raisonnement que
/// ServiceTypesFraisLocal. Refonte du 2026-10-15 (RAPPORT.md §100, Phase 1) : droits, règles du Domaine, audit, renommage, restauration.</summary>
public sealed class ServicePeriodesFraisLocal : IPeriodeFraisRepository
{
    public async Task<IReadOnlyList<PeriodeFraisApiDto>> ObtenirPeriodesFraisAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalPeriodeFraisRepository(contexte);
        var periodes = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return periodes.Select(p => new PeriodeFraisApiDto(p.Id, p.Code, p.Libelle, p.Systeme, p.EtablissementId, p.EstSupprime)).ToList();
    }

    private static List<PeriodeFraisExistante> Actives(IEnumerable<PeriodeFrais> periodes) =>
        periodes.Where(p => !p.EstSupprime).Select(p => new PeriodeFraisExistante(p.Id, p.Libelle, p.Systeme)).ToList();

    private static async Task<PeriodeFrais> ObtenirDeLEtablissementAsync(LocalPeriodeFraisRepository repository, Guid id, Guid etablissementId, CancellationToken ct)
    {
        var periode = await repository.ObtenirParIdAsync(id, ct);
        if (periode is null || (!periode.Systeme && periode.EtablissementId != etablissementId))
            throw new DomainException("Période de frais introuvable. Actualisez la liste.");

        return periode;
    }

    /// <summary>Crée une période propre à l'établissement : droit <c>periode_frais.creer</c>, règles du Domaine (longueur, caractères, doublon, au plus 12
    /// périodes actives), code technique DÉRIVÉ du libellé et unique, audit dans la même sauvegarde. Le code reçu n'est qu'une suggestion de départ.</summary>
    public async Task<Guid> CreerPeriodeFraisAsync(CreerPeriodeFraisApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.PeriodeFraisCreer, GardeDroits.MessageRefus("créer une période de frais"));
        GardeDroits.Exiger(CodesPermission.FraisParametrer, GardeDroits.RefusParametrageFrais);

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalPeriodeFraisRepository(contexte);
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;

        var toutes = await repository.ObtenirTousAsync(etablissementId, ct);
        ReglesPeriodeFrais.Valider(requete.Libelle, Actives(toutes)).LeverSiInvalide();

        var libelle = TexteNormalise.Nettoyer(requete.Libelle);
        var code = ReglesPeriodeFrais.GenererCode(string.IsNullOrWhiteSpace(requete.Code) ? libelle : requete.Code, toutes.Select(p => p.Code));
        var periode = new PeriodeFrais(code, libelle, systeme: false, etablissementId);

        repository.Ajouter(periode);
        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Creation, nameof(PeriodeFrais), periode.Id,
            new Dictionary<string, object?> { ["Code"] = code, ["Libelle"] = libelle }, module: ModulesAudit.Frais);
        await contexte.SaveChangesAsync(ct);

        return periode.Id;
    }

    /// <summary>Archive une période propre à l'établissement et RETIRE, dans la même sauvegarde, ses tarifs encore actifs (même raisonnement que pour un
    /// type de frais). Les échéanciers déjà créés ne changent pas.</summary>
    public async Task ArchiverPeriodeFraisAsync(Guid id, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.PeriodeFraisArchiver, GardeDroits.MessageRefus("archiver une période de frais"));
        GardeDroits.Exiger(CodesPermission.FraisParametrer, GardeDroits.RefusParametrageFrais);

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalPeriodeFraisRepository(contexte);
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;

        var periode = await ObtenirDeLEtablissementAsync(repository, id, etablissementId, ct);
        if (periode.Systeme)
            throw new DomainException($"« {periode.Libelle} » est une période de frais fournie par GénieSchool et ne peut pas être archivée.");
        if (periode.EstSupprime)
            return;

        var maintenant = DateTime.UtcNow;
        var tarifs = await contexte.GrillesTarifaires
            .Where(g => g.EtablissementId == etablissementId && g.PeriodeFraisId == id && !g.EstSupprime)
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

        periode.MarquerSupprime(SessionUtilisateur.UtilisateurId, maintenant);
        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Archivage, nameof(PeriodeFrais), periode.Id,
            new Dictionary<string, object?> { ["TarifsRetires"] = tarifs.Count },
            new Dictionary<string, object?> { ["Libelle"] = periode.Libelle }, ModulesAudit.Frais);
        await contexte.SaveChangesAsync(ct);
    }

    /// <summary>Corrige le libellé d'une période propre à l'établissement ; le code ne change jamais. Droit exigé : <c>periode_frais.creer</c>.</summary>
    public async Task RenommerPeriodeFraisAsync(Guid id, string libelle, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.PeriodeFraisCreer, GardeDroits.MessageRefus("renommer une période de frais"));
        GardeDroits.Exiger(CodesPermission.FraisParametrer, GardeDroits.RefusParametrageFrais);

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalPeriodeFraisRepository(contexte);
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;

        var periode = await ObtenirDeLEtablissementAsync(repository, id, etablissementId, ct);
        if (periode.Systeme)
            throw new DomainException($"« {periode.Libelle} » est une période de frais fournie par GénieSchool et ne peut pas être renommée.");
        if (periode.EstSupprime)
            throw new DomainException($"« {periode.Libelle} » est archivée : restaurez-la avant de la renommer.");

        ReglesPeriodeFrais.Valider(libelle, Actives(await repository.ObtenirTousAsync(etablissementId, ct)), ignorerId: id, creation: false).LeverSiInvalide();

        var propre = TexteNormalise.Nettoyer(libelle);
        if (propre == periode.Libelle)
            return;

        var ancien = periode.Libelle;
        periode.Renommer(propre, DateTime.UtcNow);
        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Modification, nameof(PeriodeFrais), periode.Id,
            new Dictionary<string, object?> { ["Libelle"] = propre }, new Dictionary<string, object?> { ["Libelle"] = ancien }, ModulesAudit.Frais);
        await contexte.SaveChangesAsync(ct);
    }

    /// <summary>Annule l'archivage d'une période (même garde-fous que pour un type : pas d'équivalent actif, plafond respecté). Les tarifs retirés avec elle
    /// ne reviennent pas.</summary>
    public async Task RestaurerPeriodeFraisAsync(Guid id, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.PeriodeFraisArchiver, GardeDroits.MessageRefus("restaurer une période de frais"));
        GardeDroits.Exiger(CodesPermission.FraisParametrer, GardeDroits.RefusParametrageFrais);

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalPeriodeFraisRepository(contexte);
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;

        var periode = await ObtenirDeLEtablissementAsync(repository, id, etablissementId, ct);
        if (!periode.EstSupprime)
            return;

        var verdict = ReglesPeriodeFrais.Valider(periode.Libelle, Actives(await repository.ObtenirTousAsync(etablissementId, ct)), ignorerId: id, creation: true);
        if (!verdict.EstValide)
            throw new DomainException($"« {periode.Libelle} » ne peut pas être restaurée. {verdict.Erreur(ReglesPeriodeFrais.ChampLibelle)}");

        periode.Restaurer(DateTime.UtcNow);
        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Restauration, nameof(PeriodeFrais), periode.Id,
            new Dictionary<string, object?> { ["Libelle"] = periode.Libelle }, module: ModulesAudit.Frais);
        await contexte.SaveChangesAsync(ct);
    }
}
