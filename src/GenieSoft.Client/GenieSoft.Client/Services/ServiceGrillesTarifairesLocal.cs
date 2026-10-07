using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'IGrilleTarifaireRepository (Client.Services).
/// Les champs dénormalisés du DTO (TypeFraisNom, PeriodeFraisLibelle) n'existent pas sur
/// l'entité Domain GrilleTarifaire : résolus ici en chargeant TypeFrais/PeriodeFrais via
/// LocalTypeFraisRepository/LocalPeriodeFraisRepository (déjà écrits, Tâche 4) — même
/// principe qu'ObtenirGrillesTarifairesHandler (Application) côté serveur.</summary>
public sealed class ServiceGrillesTarifairesLocal : IGrilleTarifaireRepository
{
    public async Task<IReadOnlyList<GrilleTarifaireApiDto>> ObtenirGrillesTarifairesAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        var grilles = await new LocalGrilleTarifaireRepository(contexte).ObtenirToutesAsync(etablissementId, ct);
        var typesFrais = await new LocalTypeFraisRepository(contexte).ObtenirTousAsync(etablissementId, ct);
        var periodesFrais = await new LocalPeriodeFraisRepository(contexte).ObtenirTousAsync(etablissementId, ct);

        var typesFraisParId = typesFrais.ToDictionary(t => t.Id, t => t.Nom);
        var periodesFraisParId = periodesFrais.ToDictionary(p => p.Id, p => p.Libelle);

        return grilles.Select(g => new GrilleTarifaireApiDto(
            g.Id, g.TypeFraisId, typesFraisParId.GetValueOrDefault(g.TypeFraisId, "?"),
            g.PeriodeFraisId, periodesFraisParId.GetValueOrDefault(g.PeriodeFraisId, "?"),
            (SecteurApi)g.Secteur, (TypeEnseignementApi)g.TypeEnseignement, g.Montant)).ToList();
    }

    /// <summary>Refuse désormais un type/période de frais archivé (2026-10-06, audit dédié) — même
    /// garde-fou que CreerGrilleTarifaireHandler côté serveur.</summary>
    public async Task<Guid> CreerGrilleTarifaireAsync(CreerGrilleTarifaireApiRequest requete, CancellationToken ct)
    {
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        var secteur = (Secteur)requete.Secteur;
        var typeEnseignement = (TypeEnseignement)requete.TypeEnseignement;

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();

        var typeFrais = await new LocalTypeFraisRepository(contexte).ObtenirParIdAsync(requete.TypeFraisId, ct);
        if (typeFrais is not null && typeFrais.EstSupprime)
            throw new DomainException($"« {typeFrais.Nom} » a été archivé et ne peut plus être utilisé.");

        var periodeFrais = await new LocalPeriodeFraisRepository(contexte).ObtenirParIdAsync(requete.PeriodeFraisId, ct);
        if (periodeFrais is not null && periodeFrais.EstSupprime)
            throw new DomainException($"« {periodeFrais.Libelle} » a été archivée et ne peut plus être utilisée.");

        var repository = new LocalGrilleTarifaireRepository(contexte);

        var existante = await repository.ObtenirParCombinaisonAsync(
            etablissementId, requete.TypeFraisId, requete.PeriodeFraisId, secteur, typeEnseignement, ct);
        if (existante is not null)
            throw new DomainException("Une grille tarifaire existe déjà pour cette combinaison de type de frais, période, secteur et type d'enseignement.");

        var grille = new GrilleTarifaire(etablissementId, requete.TypeFraisId, requete.PeriodeFraisId, secteur, typeEnseignement, requete.Montant);

        repository.Ajouter(grille);
        await contexte.SaveChangesAsync(ct);

        return grille.Id;
    }

    public async Task ModifierGrilleTarifaireAsync(Guid grilleTarifaireId, ModifierGrilleTarifaireApiRequest requete, CancellationToken ct)
    {
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalGrilleTarifaireRepository(contexte);
        var grille = await repository.ObtenirParIdAsync(grilleTarifaireId, etablissementId, ct)
            ?? throw new DomainException("Grille tarifaire introuvable.");

        grille.Modifier(requete.Montant, DateTime.UtcNow);
        await contexte.SaveChangesAsync(ct);
    }

    public async Task ArchiverGrilleTarifaireAsync(Guid grilleTarifaireId, CancellationToken ct)
    {
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalGrilleTarifaireRepository(contexte);
        var grille = await repository.ObtenirParIdAsync(grilleTarifaireId, etablissementId, ct)
            ?? throw new DomainException("Grille tarifaire introuvable.");

        grille.MarquerSupprime(SessionUtilisateur.UtilisateurId, DateTime.UtcNow);
        await contexte.SaveChangesAsync(ct);
    }
}
