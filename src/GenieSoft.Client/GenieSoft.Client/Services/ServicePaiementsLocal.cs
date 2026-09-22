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

/// <summary>Implémentation locale (SQLite) d'IPaiementRepository. CreerPaiementAsync
/// reproduit fidèlement CreerPaiementHandler (Application, côté serveur) : applique
/// le paiement sur l'échéancier (lève DomainException AVANT toute mutation en cas de
/// surpaiement), crée le paiement et son reçu, recalcule la synthèse financière de
/// l'élève — le tout dans une seule transaction locale (un seul SaveChangesAsync).
///
/// Ne revérifie PAS l'existence de l'élève ni du mode de paiement (portée réduite
/// assumée, voir les Global Constraints du plan) : l'échéancier et le mode de
/// paiement viennent tous deux de collections déjà chargées localement par
/// FinancesViewModel.</summary>
public sealed class ServicePaiementsLocal : IPaiementRepository
{
    public async Task<IReadOnlyList<PaiementApiDto>> ObtenirPaiementsAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalPaiementRepository(contexte);
        var paiements = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return paiements.Select(p => new PaiementApiDto(
            p.Id, p.EleveId, p.EcheancierId, p.Montant, p.DatePaiement, p.ModePaiementId, p.ReferenceTransaction, p.RecuId, p.EnregistrePar)).ToList();
    }

    public async Task<Guid> CreerPaiementAsync(CreerPaiementApiRequest requete, CancellationToken ct)
    {
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        var enregistrePar = SessionUtilisateur.UtilisateurId
            ?? throw new DomainException("Aucun utilisateur connecté — impossible d'enregistrer un paiement.");

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var echeanciers = new LocalEcheancierRepository(contexte);
        var paiements = new LocalPaiementRepository(contexte);
        var recus = new LocalRecuRepository(contexte);

        var echeancier = await echeanciers.ObtenirParIdAsync(requete.EcheancierId, etablissementId, ct)
            ?? throw new DomainException("Échéancier introuvable.");

        // Défense en profondeur : reproduit la vérification de CreerPaiementHandler
        // (Application, côté serveur). L'UI est censée ne jamais présenter une paire
        // élève/échéancier incohérente, mais la revue finale du lot 3d a trouvé un
        // enchaînement de clics ordinaires (formulaire non réinitialisé à l'ouverture)
        // qui pouvait exactement produire ce cas — voir FinancesViewModel.
        // ReinitialiserChampsFormulaire.
        if (echeancier.EleveId != requete.EleveId)
            throw new DomainException("L'élève du paiement doit correspondre à l'élève de l'échéancier.");

        var maintenant = DateTime.UtcNow;

        // Lève DomainException AVANT toute mutation si le montant dépasse le solde — surpaiement refusé, même règle que CreerPaiementHandler/Echeancier.AppliquerPaiement.
        echeancier.AppliquerPaiement(requete.Montant, maintenant);

        var paiement = new Paiement(
            etablissementId, requete.EleveId, requete.EcheancierId, requete.Montant, requete.DatePaiement,
            requete.ModePaiementId, requete.ReferenceTransaction, enregistrePar);
        paiements.Ajouter(paiement);

        var numeroRecu = $"REC-{maintenant:yyyyMMddHHmmss}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
        var recu = new Recu(etablissementId, numeroRecu, requete.EleveId, paiement.Id, requete.Montant, requete.MotifRecu, requete.DatePaiement, enregistrePar);
        recus.Ajouter(recu);
        paiement.LierRecu(recu.Id, maintenant);

        // Recalcul de la synthèse : même calcul que SyntheseFinanciereCalculateur.Calculer
        // (Application, côté serveur) — dupliqué ici plutôt que référencé, GenieSoft.Client
        // ne référence pas GenieSoft.Application (celui-ci dépend de MediatR/FluentValidation,
        // inutiles côté client).
        var tousEcheanciers = await echeanciers.ObtenirTousAsync(etablissementId, ct);
        var echeanciersEleve = tousEcheanciers.Where(e => e.EleveId == requete.EleveId).ToList();
        var totalDu = echeanciersEleve.Sum(e => e.MontantTotal);
        var totalPaye = echeanciersEleve.Sum(e => e.MontantPaye);
        var soldeRestant = Math.Max(0m, totalDu - totalPaye);
        var statut = totalDu == 0m || totalPaye == 0m
            ? StatutPaiementEleve.AJour
            : totalPaye >= totalDu ? StatutPaiementEleve.Solde : StatutPaiementEleve.Partiel;

        var syntheses = new LocalSyntheseFinanciereEleveRepository(contexte);
        var synthesesExistantes = await syntheses.ObtenirTousAsync(etablissementId, ct);
        var syntheseExistante = synthesesExistantes.FirstOrDefault(s => s.EleveId == requete.EleveId);
        if (syntheseExistante is null)
            syntheses.Ajouter(new SyntheseFinanciereEleve(etablissementId, requete.EleveId, totalDu, totalPaye, soldeRestant, statut));
        else
            syntheseExistante.Recalculer(totalDu, totalPaye, soldeRestant, statut, maintenant);

        await contexte.SaveChangesAsync(ct);

        return paiement.Id;
    }
}
