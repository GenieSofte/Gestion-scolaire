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

/// <summary>Une classe d'un niveau qui a un tarif pour le type : elle reçoit le frais, sauf si elle est exclue.</summary>
public sealed record ClasseReglageFrais(Guid ClasseId, string Nom, string Niveau, bool Exclue);

/// <summary>La date limite d'une période du type pour l'année active ; <c>null</c> tant qu'aucune n'est fixée.</summary>
public sealed record EcheanceReglageFrais(Guid PeriodeId, string Periode, DateTime? DateLimite);

public sealed record ReglagesTypeFrais(string Annee, DateTime DebutAnnee, DateTime FinAnnee, IReadOnlyList<ClasseReglageFrais> Classes, IReadOnlyList<EcheanceReglageFrais> Echeances);

/// <summary>Finances, Travail 2c : ce qui précise un type de frais, classe par classe (exceptions) et période par période (dates limites).</summary>
public interface IServiceReglagesTypeFrais
{
    /// <summary><c>null</c> quand aucune année scolaire n'est active.</summary>
    Task<ReglagesTypeFrais?> ChargerAsync(Guid typeFraisId, CancellationToken ct);

    /// <summary>Exclut ou réintègre une classe. Rend le nombre de frais facturés d'office par une réintégration (0 pour une exclusion).</summary>
    Task<int> DefinirExclusionAsync(Guid typeFraisId, Guid classeId, bool exclue, CancellationToken ct);

    Task DefinirEcheanceAsync(Guid typeFraisId, Guid periodeId, DateTime dateLimite, CancellationToken ct);
}

public sealed class ServiceReglagesTypeFraisLocal : IServiceReglagesTypeFrais
{
    public async Task<ReglagesTypeFrais?> ChargerAsync(Guid typeFraisId, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        if (await AnneeActiveAsync(contexte, etablissementId, ct) is not { } annee) return null;

        var tarifs = await contexte.GrillesTarifaires.AsNoTracking()
            .Where(g => g.EtablissementId == etablissementId && g.TypeFraisId == typeFraisId && !g.EstSupprime && g.NiveauClasseId != null).ToListAsync(ct);
        var niveauIds = tarifs.Select(t => t.NiveauClasseId!.Value).ToHashSet();
        var niveaux = await contexte.NiveauxClasses.AsNoTracking().Where(n => niveauIds.Contains(n.Id)).ToDictionaryAsync(n => n.Id, n => n.Nom, ct);
        // shortcut: le secteur et le type d'enseignement du tarif ne filtrent pas cette liste ; à affiner si une école mélange les deux.
        var classes = await contexte.Classes.AsNoTracking()
            .Where(c => c.EtablissementId == etablissementId && c.AnneeScolaireId == annee.Id && !c.EstSupprime && niveauIds.Contains(c.NiveauClasseId))
            .ToListAsync(ct);
        var exclues = (await contexte.ClassesExcluesFrais.AsNoTracking()
            .Where(x => x.EtablissementId == etablissementId && x.TypeFraisId == typeFraisId && !x.EstSupprime).Select(x => x.ClasseId).ToListAsync(ct)).ToHashSet();

        var periodeIds = tarifs.Select(t => t.PeriodeFraisId).Distinct().ToList();
        var periodes = await contexte.PeriodesFrais.AsNoTracking().Where(p => periodeIds.Contains(p.Id)).ToListAsync(ct);
        var dates = await contexte.EcheancesFrais.AsNoTracking()
            .Where(e => e.EtablissementId == etablissementId && e.TypeFraisId == typeFraisId && e.AnneeScolaireId == annee.Id && !e.EstSupprime)
            .ToDictionaryAsync(e => e.PeriodeFraisId, e => e.DateLimite, ct);
        // Rattrapage à l'ouverture : des frais facturés avant le réglage de leur date (§243) la reçoivent ici.
        if (await DaterFraisSansDateAsync(contexte, etablissementId, typeFraisId, annee.Id, dates, ct) > 0) await contexte.SaveChangesAsync(ct);

        return new ReglagesTypeFrais(annee.Libelle, annee.DateDebut, annee.DateFin,
            classes.Select(c => new ClasseReglageFrais(c.Id, c.Nom, niveaux.GetValueOrDefault(c.NiveauClasseId, ""), exclues.Contains(c.Id)))
                .OrderBy(c => c.Niveau, StringComparer.CurrentCultureIgnoreCase).ThenBy(c => c.Nom, StringComparer.CurrentCultureIgnoreCase).ToList(),
            periodes.Select(p => new EcheanceReglageFrais(p.Id, p.Libelle, dates.TryGetValue(p.Id, out var d) ? d : null))
                .OrderBy(e => e.DateLimite ?? DateTime.MaxValue).ThenBy(e => e.Periode, StringComparer.CurrentCultureIgnoreCase).ToList());
    }

    /// <summary>Exclure ne retire aucun frais déjà facturé (§3.3). Réintégrer facture d'office les élèves de la classe si le type est obligatoire.
    /// La ligne d'exception est unique par type × classe : on la restaure au lieu d'en créer une seconde.</summary>
    public async Task<int> DefinirExclusionAsync(Guid typeFraisId, Guid classeId, bool exclue, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.FraisParametrer, GardeDroits.RefusParametrageFrais);

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        var id = ClasseExclueFrais.IdentifiantPour(etablissementId, typeFraisId, classeId);
        var ligne = await contexte.ClassesExcluesFrais.FirstOrDefaultAsync(x => x.Id == id, ct);
        var maintenant = DateTime.UtcNow;

        if (exclue)
        {
            if (ligne is null) contexte.ClassesExcluesFrais.Add(new ClasseExclueFrais(etablissementId, typeFraisId, classeId));
            else if (ligne.EstSupprime) ligne.Restaurer(maintenant);
            else return 0;
        }
        else
        {
            if (ligne is null || ligne.EstSupprime) return 0;
            ligne.MarquerSupprime(SessionUtilisateur.UtilisateurId, maintenant);
        }

        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Modification, nameof(ClasseExclueFrais), id,
            new Dictionary<string, object?> { ["TypeFraisId"] = typeFraisId, ["ClasseId"] = classeId, ["Exclue"] = exclue }, null, ModulesAudit.Frais);
        await using var transaction = await contexte.Database.BeginTransactionAsync(ct);
        await contexte.SaveChangesAsync(ct);
        var factures = exclue ? 0 : (await FacturationAutomatiqueLocale.RattraperAsync(contexte, etablissementId, "classe réintégrée", ct)).Count;
        await contexte.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return factures;
    }

    /// <summary>La date est copiée sur les PROCHAINS frais ; ceux déjà facturés gardent la leur (Travail 1d).</summary>
    public async Task DefinirEcheanceAsync(Guid typeFraisId, Guid periodeId, DateTime dateLimite, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.FraisParametrer, GardeDroits.RefusParametrageFrais);

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        var annee = await AnneeActiveAsync(contexte, etablissementId, ct)
            ?? throw new DomainException("Aucune année scolaire n'est en cours : créez-la avant de fixer une date limite.");
        var id = EcheanceFrais.IdentifiantPour(etablissementId, typeFraisId, periodeId, annee.Id);
        var echeance = await contexte.EcheancesFrais.FirstOrDefaultAsync(e => e.Id == id, ct);
        DateTime? avant = echeance is { EstSupprime: false } ? echeance.DateLimite : null;

        if (echeance is null)
        {
            contexte.EcheancesFrais.Add(new EcheanceFrais(etablissementId, typeFraisId, periodeId, annee, dateLimite));
        }
        else
        {
            if (echeance.EstSupprime) echeance.Restaurer(DateTime.UtcNow);
            echeance.Modifier(dateLimite, annee, DateTime.UtcNow);
        }

        await DaterFraisSansDateAsync(contexte, etablissementId, typeFraisId, annee.Id, new Dictionary<Guid, DateTime> { [periodeId] = dateLimite }, ct);

        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Modification, nameof(EcheanceFrais), id,
            new Dictionary<string, object?> { ["DateLimite"] = dateLimite.Date }, new Dictionary<string, object?> { ["DateLimite"] = avant }, ModulesAudit.Frais);
        await contexte.SaveChangesAsync(ct);
    }

    /// <summary>Frais facturés avant qu'une date existe : ils la reçoivent, sinon ils restent « à jour » pour toujours. Ceux qui ont déjà une date la gardent.</summary>
    private static async Task<int> DaterFraisSansDateAsync(GenieSoftLocalDbContext contexte, Guid etablissementId, Guid typeFraisId, Guid anneeId,
        IReadOnlyDictionary<Guid, DateTime> datesParPeriode, CancellationToken ct)
    {
        var periodes = datesParPeriode.Keys.ToList();
        var sansDate = await contexte.Echeanciers
            .Where(e => e.EtablissementId == etablissementId && e.TypeFraisId == typeFraisId && periodes.Contains(e.PeriodeFraisId)
                        && e.AnneeScolaireId == anneeId && e.Echeance == null && !e.EstSupprime)
            .ToListAsync(ct);
        foreach (var frais in sansDate) frais.FixerEcheanceSiAbsente(datesParPeriode[frais.PeriodeFraisId], DateTime.UtcNow);
        return sansDate.Count;
    }

    private static async Task<AnneeScolaire?> AnneeActiveAsync(GenieSoftLocalDbContext contexte, Guid etablissementId, CancellationToken ct) =>
        AnneeScolaire.Active(await new LocalAnneeScolaireRepository(contexte).ObtenirToutesAsync(etablissementId, ct), DateTime.UtcNow);
}
