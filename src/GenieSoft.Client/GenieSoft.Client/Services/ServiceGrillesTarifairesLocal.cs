using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Regles;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'IGrilleTarifaireRepository (Client.Services).
/// Les champs dénormalisés du DTO (TypeFraisNom, PeriodeFraisLibelle) n'existent pas sur
/// l'entité Domain GrilleTarifaire : résolus ici en chargeant TypeFrais/PeriodeFrais via
/// LocalTypeFraisRepository/LocalPeriodeFraisRepository (déjà écrits, Tâche 4) — même
/// principe qu'ObtenirGrillesTarifairesHandler (Application) côté serveur.
/// Refonte du 2026-10-15 (RAPPORT.md §100, Phase 1) : droits, règles du Domaine, audit, niveau obligatoire, secteur imposé.</summary>
public sealed class ServiceGrillesTarifairesLocal : IGrilleTarifaireRepository
{
    public async Task<IReadOnlyList<GrilleTarifaireApiDto>> ObtenirGrillesTarifairesAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        var grilles = await new LocalGrilleTarifaireRepository(contexte).ObtenirToutesAsync(etablissementId, ct);
        var typesFrais = await new LocalTypeFraisRepository(contexte).ObtenirTousAsync(etablissementId, ct);
        var periodesFrais = await new LocalPeriodeFraisRepository(contexte).ObtenirTousAsync(etablissementId, ct);
        var niveauxClasses = await new LocalNiveauClasseRepository(contexte).ObtenirTousAsync(etablissementId, ct);

        var typesFraisParId = typesFrais.ToDictionary(t => t.Id, t => t.Nom);
        var periodesFraisParId = periodesFrais.ToDictionary(p => p.Id, p => p.Libelle);
        var niveauxClassesParId = niveauxClasses.ToDictionary(n => n.Id, n => n.Nom);

        return grilles.Select(g => new GrilleTarifaireApiDto(
            g.Id, g.TypeFraisId, typesFraisParId.GetValueOrDefault(g.TypeFraisId, "?"),
            g.PeriodeFraisId, periodesFraisParId.GetValueOrDefault(g.PeriodeFraisId, "?"),
            (SecteurApi)g.Secteur, (TypeEnseignementApi)g.TypeEnseignement, g.Montant,
            g.NiveauClasseId, g.NiveauClasseId is { } id ? niveauxClassesParId.GetValueOrDefault(id, "?") : null)).ToList();
    }

    /// <summary>Crée un tarif (RAPPORT.md §100, Phase 1) : droit <c>grille_tarifaire.creer</c> ; niveau de classe OBLIGATOIRE ; montant en FCFA entiers dans
    /// les bornes du Domaine ; type de frais et période actifs ; type d'enseignement activé pour l'établissement ; un seul tarif par (type, période, niveau).
    /// Le SECTEUR reçu est ignoré au profit de celui de l'établissement : le montant n'est de toute façon retrouvé qu'avec lui, et un tarif posé sur
    /// l'autre secteur ne s'appliquerait à aucune classe, sans aucun signal (RAPPORT.md §100.3, A1).</summary>
    public async Task<Guid> CreerGrilleTarifaireAsync(CreerGrilleTarifaireApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.GrilleTarifaireCreer, GardeDroits.MessageRefus("ajouter un tarif"));
        GardeDroits.Exiger(CodesPermission.FraisParametrer, GardeDroits.RefusParametrageFrais);

        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        var typeEnseignement = (TypeEnseignement)requete.TypeEnseignement;

        ReglesTarif.Valider(requete.TypeFraisId, requete.PeriodeFraisId, requete.NiveauClasseId, requete.Montant).LeverSiInvalide();

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();

        var typeFrais = await new LocalTypeFraisRepository(contexte).ObtenirParIdAsync(requete.TypeFraisId, ct);
        if (typeFrais is null || (!typeFrais.Systeme && typeFrais.EtablissementId != etablissementId))
            throw new DomainException("Le type de frais choisi est introuvable. Actualisez la liste.");
        if (typeFrais.EstSupprime)
            throw new DomainException($"« {typeFrais.Nom} » a été archivé et ne peut plus être utilisé.");

        var periodeFrais = await new LocalPeriodeFraisRepository(contexte).ObtenirParIdAsync(requete.PeriodeFraisId, ct);
        if (periodeFrais is null || (!periodeFrais.Systeme && periodeFrais.EtablissementId != etablissementId))
            throw new DomainException("La période choisie est introuvable. Actualisez la liste.");
        if (periodeFrais.EstSupprime)
            throw new DomainException($"« {periodeFrais.Libelle} » a été archivée et ne peut plus être utilisée.");

        var niveauClasse = await new LocalNiveauClasseRepository(contexte).ObtenirParIdAsync(requete.NiveauClasseId!.Value, etablissementId, ct)
            ?? throw new DomainException("Le niveau de classe choisi est introuvable ou archivé. Actualisez la liste.");

        var typesActifs = await contexte.EtablissementsTypesEnseignementActifs
            .Where(t => t.EtablissementId == etablissementId && !t.EstSupprime)
            .Select(t => t.TypeEnseignement)
            .ToListAsync(ct);
        if (typesActifs.Count > 0 && !typesActifs.Contains(typeEnseignement))
            throw new DomainException("Ce type d'enseignement n'est pas activé pour votre établissement. Il se choisit dans Paramètres > Identité.");

        var etablissement = await new LocalEtablissementRepository(contexte).ObtenirParIdAsync(etablissementId, ct);
        var secteur = etablissement?.Secteur ?? (Secteur)requete.Secteur;

        var repository = new LocalGrilleTarifaireRepository(contexte);
        var existante = await repository.ObtenirParCombinaisonAsync(
            etablissementId, requete.TypeFraisId, requete.PeriodeFraisId, secteur, typeEnseignement, requete.NiveauClasseId, ct);
        if (existante is not null)
            throw new DomainException($"Un tarif existe déjà pour {niveauClasse.Nom}, « {typeFrais.Nom} » et « {periodeFrais.Libelle} ». Modifiez son montant au lieu d'en créer un second.");

        var grille = new GrilleTarifaire(
            etablissementId, requete.TypeFraisId, requete.PeriodeFraisId, secteur, typeEnseignement, requete.Montant, requete.NiveauClasseId);

        grille.RattacherAnnee(AnneeScolaire.Active(await contexte.AnneesScolaires.Where(a => a.EtablissementId == etablissementId).ToListAsync(ct), DateTime.UtcNow)?.Id); // Travail 12c
        repository.Ajouter(grille);
        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Creation, nameof(GrilleTarifaire), grille.Id,
            new Dictionary<string, object?>
            {
                ["Type"] = typeFrais.Nom,
                ["Periode"] = periodeFrais.Libelle,
                ["Niveau"] = niveauClasse.Nom,
                ["Montant"] = requete.Montant,
            },
            module: ModulesAudit.Frais);

        // Finances, Travail 2a : le nouveau tarif s'applique tout de suite aux élèves déjà inscrits, dans la même transaction.
        await using var transaction = await contexte.Database.BeginTransactionAsync(ct);
        await contexte.SaveChangesAsync(ct);
        await FacturationAutomatiqueLocale.RattraperAsync(contexte, etablissementId, "ajout d'un tarif", ct);
        await contexte.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return grille.Id;
    }

    /// <summary>Résolution locale (RAPPORT.md §74) : priorité à la grille du niveau de la classe
    /// de l'élève, repli sur la grille générique de la même combinaison secteur × type
    /// d'enseignement. Jamais d'exception pour "rien trouvé" — l'assignation de frais reste
    /// possible en saisie manuelle.</summary>
    public async Task<decimal?> ResoudreMontantSuggereAsync(Guid typeFraisId, Guid periodeFraisId, Guid classeId, CancellationToken ct)
    {
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();

        var classe = await new LocalClasseRepository(contexte).ObtenirParIdAsync(classeId, etablissementId, ct);
        if (classe is null) return null;

        var etablissement = await new LocalEtablissementRepository(contexte).ObtenirParIdAsync(etablissementId, ct);
        if (etablissement is null) return null;

        var repository = new LocalGrilleTarifaireRepository(contexte);

        var specifique = await repository.ObtenirParCombinaisonAsync(
            etablissementId, typeFraisId, periodeFraisId, etablissement.Secteur, classe.TypeEnseignement, classe.NiveauClasseId, ct);
        if (specifique is not null) return specifique.Montant;

        var generique = await repository.ObtenirParCombinaisonAsync(
            etablissementId, typeFraisId, periodeFraisId, etablissement.Secteur, classe.TypeEnseignement, null, ct);
        return generique?.Montant;
    }

    /// <summary>Change le montant d'un tarif : droit <c>grille_tarifaire.modifier</c>, mêmes bornes que la création, ancien et nouveau montant consignés dans
    /// l'audit. Les échéanciers déjà créés ne changent pas (leur montant est copié à la création).</summary>
    public async Task ModifierGrilleTarifaireAsync(Guid grilleTarifaireId, ModifierGrilleTarifaireApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.GrilleTarifaireModifier, GardeDroits.MessageRefus("modifier un tarif"));
        GardeDroits.Exiger(CodesPermission.FraisParametrer, GardeDroits.RefusParametrageFrais);
        ReglesTarif.ValiderMontant(requete.Montant).LeverSiInvalide();

        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalGrilleTarifaireRepository(contexte);
        var grille = await repository.ObtenirParIdAsync(grilleTarifaireId, etablissementId, ct)
            ?? throw new DomainException("Ce tarif n'existe plus. Actualisez la liste.");

        if (grille.Montant == requete.Montant)
            return;

        var noms = await AuditFrais.ChargerNomsAsync(contexte, etablissementId, ct);
        var anciennes = AuditFrais.Tarif(grille, noms);

        grille.Modifier(requete.Montant, DateTime.UtcNow);
        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Modification, nameof(GrilleTarifaire), grille.Id, AuditFrais.Tarif(grille, noms), anciennes, ModulesAudit.Frais);
        await contexte.SaveChangesAsync(ct);
    }

    /// <summary>Retire un tarif (archivage) : droit <c>grille_tarifaire.archiver</c>. Les échéanciers déjà créés ne changent pas ; les prochaines assignations
    /// pour ce niveau n'auront plus de montant suggéré.</summary>
    public async Task ArchiverGrilleTarifaireAsync(Guid grilleTarifaireId, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.GrilleTarifaireArchiver, GardeDroits.MessageRefus("retirer un tarif"));
        GardeDroits.Exiger(CodesPermission.FraisParametrer, GardeDroits.RefusParametrageFrais);

        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalGrilleTarifaireRepository(contexte);
        var grille = await repository.ObtenirParIdAsync(grilleTarifaireId, etablissementId, ct)
            ?? throw new DomainException("Ce tarif n'existe plus. Actualisez la liste.");

        // Finances, Travail 2 : un frais obligatoire garde au moins un tarif. Les frais déjà facturés ne changent pas.
        var type = await contexte.TypesFrais.AsNoTracking().FirstOrDefaultAsync(t => t.Id == grille.TypeFraisId, ct);
        var autres = await contexte.GrillesTarifaires.AsNoTracking()
            .Where(g => g.EtablissementId == etablissementId && g.TypeFraisId == grille.TypeFraisId && g.Id != grille.Id && !g.EstSupprime).ToListAsync(ct);
        if (type is not null && FacturationAutomatique.MotifObligatoireSansTarif(type, autres) is { } motif)
            throw new DomainException(motif);

        var noms = await AuditFrais.ChargerNomsAsync(contexte, etablissementId, ct);
        grille.MarquerSupprime(SessionUtilisateur.UtilisateurId, DateTime.UtcNow);
        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Archivage, nameof(GrilleTarifaire), grille.Id, null, AuditFrais.Tarif(grille, noms), ModulesAudit.Frais);
        await contexte.SaveChangesAsync(ct);
    }

    // ---------- Finances, Travail 2 (§3.3) : changer ou retirer un tarif ne réécrit jamais le passé ----------

    public async Task<(int Factures, int NonPayes)> CompterFraisDuTarifAsync(Guid grilleTarifaireId, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var frais = await FraisDuTarifAsync(contexte, grilleTarifaireId, suivis: false, ct);
        return (frais.Count, frais.Count(f => f.MontantPaye == 0m));
    }

    public async Task<int> MettreAJourFraisNonPayesAsync(Guid grilleTarifaireId, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.FraisParametrer, GardeDroits.RefusParametrageFrais);
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var grille = await contexte.GrillesTarifaires.AsNoTracking().FirstOrDefaultAsync(g => g.Id == grilleTarifaireId, ct)
            ?? throw new DomainException("Ce tarif n'existe plus. Actualisez la liste.");
        var maintenant = DateTime.UtcNow;
        var aJour = (await FraisDuTarifAsync(contexte, grilleTarifaireId, suivis: true, ct))
            .Where(f => f.MontantPaye == 0m && f.MontantTotal != grille.Montant && f.MontantReduction <= grille.Montant).ToList();
        foreach (var f in aJour)
        {
            var avant = f.MontantTotal;
            f.Modifier(grille.Montant, f.Echeance, f.MontantReduction, f.MotifReduction, maintenant);
            JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Modification, nameof(Echeancier), f.Id,
                new Dictionary<string, object?> { ["MontantTotal"] = f.MontantTotal, ["Origine"] = "mise à jour du tarif" },
                new Dictionary<string, object?> { ["MontantTotal"] = avant }, ModulesAudit.Frais);
        }
        await contexte.SaveChangesAsync(ct);
        return aJour.Count;
    }

    public async Task<int> AnnulerFraisNonPayesAsync(Guid grilleTarifaireId, string motif, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.FraisAnnuler, "Annuler des frais est réservé à la direction et à la comptabilité.");
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var maintenant = DateTime.UtcNow;
        var aAnnuler = (await FraisDuTarifAsync(contexte, grilleTarifaireId, suivis: true, ct)).Where(f => f.MontantPaye == 0m).ToList();
        foreach (var f in aAnnuler)
        {
            f.Annuler(motif, SessionUtilisateur.UtilisateurId, maintenant);
            JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Modification, nameof(Echeancier), f.Id,
                new Dictionary<string, object?> { ["Etat"] = f.Etat.ToString(), ["Motif"] = f.MotifEtat },
                new Dictionary<string, object?> { ["Etat"] = nameof(EtatEcheancier.Actif) }, ModulesAudit.Frais);
        }
        await contexte.SaveChangesAsync(ct);
        return aAnnuler.Count;
    }

    /// <summary>Frais actifs de l'année active, de même type et période que le tarif, pour les élèves inscrits dans une classe de son niveau.</summary>
    private static async Task<List<Echeancier>> FraisDuTarifAsync(GenieSoftLocalDbContext contexte, Guid grilleTarifaireId, bool suivis, CancellationToken ct)
    {
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        var grille = await contexte.GrillesTarifaires.AsNoTracking()
            .FirstOrDefaultAsync(g => g.Id == grilleTarifaireId && g.EtablissementId == etablissementId, ct);
        var annees = await new LocalAnneeScolaireRepository(contexte).ObtenirToutesAsync(etablissementId, ct);
        if (grille?.NiveauClasseId is not { } niveauId || AnneeScolaire.Active(annees, DateTime.UtcNow) is not { } annee) return [];

        var classes = contexte.Classes.Where(c => c.EtablissementId == etablissementId && c.NiveauClasseId == niveauId).Select(c => c.Id);
        var eleves = contexte.Inscriptions
            .Where(i => i.EtablissementId == etablissementId && i.AnneeScolaireId == annee.Id && !i.EstSupprime && classes.Contains(i.ClasseId))
            .Select(i => i.EleveId);
        var requete = contexte.Echeanciers.Where(e => e.EtablissementId == etablissementId && !e.EstSupprime && e.Etat == EtatEcheancier.Actif
            && e.AnneeScolaireId == annee.Id && e.TypeFraisId == grille.TypeFraisId && e.PeriodeFraisId == grille.PeriodeFraisId
            && eleves.Contains(e.EleveId));
        return suivis ? await requete.ToListAsync(ct) : await requete.AsNoTracking().ToListAsync(ct);
    }
}
