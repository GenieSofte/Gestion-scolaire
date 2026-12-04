using Microsoft.EntityFrameworkCore;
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

/// <summary>Implémentation locale (SQLite) d'IDepenseRepository. Reproduit fidèlement
/// CreerDepenseHandler/AnnulerDepenseHandler (Application, côté serveur) : vérifie la catégorie et
/// le mode de paiement (existence, non archivés) avant d'enregistrer.</summary>
public sealed class ServiceDepensesLocal : IDepenseRepository
{
    public async Task<IReadOnlyList<DepenseApiDto>> ObtenirDepensesAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalDepenseRepository(contexte);
        var depenses = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return depenses.Select(d => new DepenseApiDto(
            d.Id, d.CategorieDepenseId, d.ModePaiementId, d.Montant, d.DateDepense, d.Fournisseur, d.ReferenceFacture,
            d.CheminJustificatif, d.Description, d.EnregistrePar, d.Annulee, d.MotifAnnulation, d.EnseignantId, d.MoisPaye, d.NombreHeures)).ToList();
    }

    public async Task<Guid> CreerDepenseAsync(CreerDepenseApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.DepenseCreer, GardeDroits.MessageRefus("créer une dépense"));

        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        var enregistrePar = SessionUtilisateur.UtilisateurId
            ?? throw new DomainException("Aucun utilisateur connecté — impossible d'enregistrer une dépense.");

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var depenses = new LocalDepenseRepository(contexte);

        var categorie = await new LocalCategorieDepenseRepository(contexte).ObtenirParIdAsync(requete.CategorieDepenseId, ct)
            ?? throw new DomainException("Catégorie de dépense introuvable.");
        if (categorie.EstSupprime)
            throw new DomainException($"« {categorie.Nom} » a été archivée et ne peut plus être utilisée pour une nouvelle dépense.");

        var modePaiement = await new LocalModePaiementRepository(contexte).ObtenirParIdAsync(requete.ModePaiementId, ct)
            ?? throw new DomainException("Mode de paiement introuvable.");
        if (modePaiement.EstSupprime)
            throw new DomainException($"« {modePaiement.Libelle} » a été archivé et ne peut plus être utilisé pour une nouvelle dépense.");

        var depense = new Depense(
            etablissementId, requete.CategorieDepenseId, requete.ModePaiementId, requete.Montant, requete.DateDepense,
            requete.Fournisseur, requete.ReferenceFacture, requete.CheminJustificatif, requete.Description, enregistrePar);
        depense.RattacherAnnee(AnneeScolaire.Active(await contexte.AnneesScolaires.Where(a => a.EtablissementId == etablissementId).ToListAsync(ct), requete.DateDepense)?.Id); // Travail 12c
        depenses.Ajouter(depense);

        await contexte.SaveChangesAsync(ct);

        return depense.Id;
    }

    public async Task AnnulerDepenseAsync(Guid id, string motifAnnulation, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.DepenseAnnuler, GardeDroits.MessageRefus("annuler une dépense"));

        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var depenses = new LocalDepenseRepository(contexte);

        var depense = await depenses.ObtenirParIdAsync(id, etablissementId, ct)
            ?? throw new DomainException("Dépense introuvable.");

        // Lève DomainException si déjà annulée — garde-fou load-bearing, même raisonnement qu'AnnulerDepenseHandler.
        depense.Annuler(motifAnnulation, DateTime.UtcNow);

        await contexte.SaveChangesAsync(ct);
    }
}
