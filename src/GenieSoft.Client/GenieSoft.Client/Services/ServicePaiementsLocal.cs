using GenieSoft.Domain.Common;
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
/// reproduit fidèlement CreerPaiementHandler (Application, côté serveur) : vérifie le mode de
/// paiement (existence, non archivé) et l'unicité du numéro de reçu, applique le paiement sur
/// l'échéancier (lève DomainException AVANT toute mutation en cas de surpaiement), crée le
/// paiement et son reçu, recalcule la synthèse financière de l'élève — le tout dans une seule
/// transaction locale (un seul SaveChangesAsync).
///
/// Ne revérifie PAS l'existence de l'élève (portée réduite assumée, voir les Global Constraints
/// du plan) : l'échéancier vient d'une collection déjà chargée localement par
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
        GardeDroits.Exiger(CodesPermission.PaiementCreer, GardeDroits.MessageRefus("enregistrer un paiement"));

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

        var modePaiement = await new LocalModePaiementRepository(contexte).ObtenirParIdAsync(requete.ModePaiementId, ct)
            ?? throw new DomainException("Mode de paiement introuvable.");
        if (modePaiement.EstSupprime)
            throw new DomainException($"« {modePaiement.Libelle} » a été archivé et ne peut plus être utilisé pour un nouveau paiement.");

        // Audit équipe pluridisciplinaire dédié à "Enregistrer un paiement" (RAPPORT.md) : utilise
        // désormais le numéro de reçu proposé par le ViewModel (horodatage + suffixe aléatoire,
        // résistant aux collisions même sans réseau) au lieu d'en générer un autre en silence —
        // jusqu'ici, le numéro affiché à l'écran n'était jamais celui réellement enregistré hors
        // ligne. Vérification d'unicité avant insertion, même raisonnement que CreerPaiementHandler.
        var recusExistants = await recus.ObtenirTousAsync(etablissementId, ct);
        if (recusExistants.Any(r => string.Equals(r.NumeroRecu.Trim(), requete.NumeroRecu.Trim(), StringComparison.OrdinalIgnoreCase)))
            throw new DomainException($"Le numéro de reçu « {requete.NumeroRecu.Trim()} » est déjà utilisé. Générez-en un nouveau.");

        var maintenant = DateTime.UtcNow;

        // Lève DomainException AVANT toute mutation si le montant dépasse le solde — surpaiement refusé, même règle que CreerPaiementHandler/Echeancier.AppliquerPaiement.
        echeancier.AppliquerPaiement(requete.Montant, maintenant);

        var paiement = new Paiement(
            etablissementId, requete.EleveId, requete.EcheancierId, requete.Montant, requete.DatePaiement,
            requete.ModePaiementId, requete.ReferenceTransaction, enregistrePar);
        paiements.Ajouter(paiement);

        var recu = new Recu(etablissementId, requete.NumeroRecu.Trim(), requete.EleveId, paiement.Id, requete.Montant, requete.MotifRecu, requete.DatePaiement, enregistrePar);
        recus.Ajouter(recu);
        paiement.LierRecu(recu.Id, maintenant);

        // Recalcul de la synthèse : même calcul que SyntheseFinanciereCalculateur.Calculer
        // (Application, côté serveur) — dupliqué ici plutôt que référencé, GenieSoft.Client
        // ne référence pas GenieSoft.Application (celui-ci dépend de MediatR/FluentValidation,
        // inutiles côté client).
        var tousEcheanciers = await echeanciers.ObtenirTousAsync(etablissementId, ct);
        var echeanciersEleve = tousEcheanciers.Where(e => e.EleveId == requete.EleveId).ToList();
        var (totalDu, totalPaye, soldeRestant) = SituationPaiement.Totaux(echeanciersEleve.Where(e => !e.EstSupprime).Select(e => (e.NetDu, e.MontantPaye)));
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

    /// <summary>Point 13.1 de l'audit (paiement groupé) — même raisonnement que
    /// CreerPaiementAsync ci-dessus, répété une fois par échéancier, mais la synthèse
    /// financière de l'élève n'est recalculée QU'UNE FOIS, après l'application de tous
    /// les paiements, et une seule transaction locale (un seul SaveChangesAsync)
    /// couvre l'ensemble — tout ou rien.</summary>
    public async Task<IReadOnlyList<Guid>> CreerPaiementsAsync(CreerPaiementsApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.PaiementCreer, GardeDroits.MessageRefus("enregistrer un paiement"));

        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        var enregistrePar = SessionUtilisateur.UtilisateurId
            ?? throw new DomainException("Aucun utilisateur connecté — impossible d'enregistrer un paiement.");

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var echeanciers = new LocalEcheancierRepository(contexte);
        var paiements = new LocalPaiementRepository(contexte);
        var recus = new LocalRecuRepository(contexte);

        var modePaiement = await new LocalModePaiementRepository(contexte).ObtenirParIdAsync(requete.ModePaiementId, ct)
            ?? throw new DomainException("Mode de paiement introuvable.");
        if (modePaiement.EstSupprime)
            throw new DomainException($"« {modePaiement.Libelle} » a été archivé et ne peut plus être utilisé pour un nouveau paiement.");

        if (requete.Lignes.Count == 0)
            throw new DomainException("Choisissez au moins un frais à payer.");
        if (requete.Lignes.Select(l => l.EcheancierId).Distinct().Count() != requete.Lignes.Count)
            throw new DomainException("Une même échéance apparaît deux fois dans ce paiement.");
        // Travail 16 : un seul reçu pour tout le lot, au numéro de la première ligne.
        var numero = requete.Lignes[0].NumeroRecu.Trim();
        var recusExistants = await recus.ObtenirTousAsync(etablissementId, ct);
        if (recusExistants.Any(r => string.Equals(r.NumeroRecu.Trim(), numero, StringComparison.OrdinalIgnoreCase)))
            throw new DomainException($"Le numéro de reçu « {numero} » est déjà utilisé. Générez-en un nouveau.");
        var lignesValidees = new List<(Echeancier Echeancier, PaiementLigneApiRequest Item)>();

        foreach (var item in requete.Lignes)
        {

            var echeancier = await echeanciers.ObtenirParIdAsync(item.EcheancierId, etablissementId, ct)
                ?? throw new DomainException("Un des échéanciers sélectionnés est introuvable.");
            if (echeancier.EleveId != requete.EleveId)
                throw new DomainException("L'élève du paiement doit correspondre à l'élève de l'échéancier.");
            if (item.Montant > echeancier.Solde)
                throw new DomainException($"Le montant dépasse le reste dû de l'échéance ({echeancier.Solde:N0} FCFA).");

            lignesValidees.Add((echeancier, item));
        }

        var maintenant = DateTime.UtcNow;
        var idsCrees = new List<Guid>();
        Recu? recu = null;

        foreach (var (echeancier, item) in lignesValidees)
        {
            echeancier.AppliquerPaiement(item.Montant, maintenant);

            var paiement = new Paiement(
                etablissementId, requete.EleveId, item.EcheancierId, item.Montant, requete.DatePaiement,
                requete.ModePaiementId, item.ReferenceTransaction, enregistrePar);
            paiements.Ajouter(paiement);

            if (recu is null)
            {
                recu = new Recu(etablissementId, numero, requete.EleveId, paiement.Id,
                    lignesValidees.Sum(l => l.Item.Montant), item.MotifRecu, requete.DatePaiement, enregistrePar);
                recus.Ajouter(recu);
            }
            paiement.LierRecu(recu.Id, maintenant);

            idsCrees.Add(paiement.Id);
        }

        var tousEcheanciers = await echeanciers.ObtenirTousAsync(etablissementId, ct);
        var echeanciersEleve = tousEcheanciers.Where(e => e.EleveId == requete.EleveId).ToList();
        var (totalDu, totalPaye, soldeRestant) = SituationPaiement.Totaux(echeanciersEleve.Where(e => !e.EstSupprime).Select(e => (e.NetDu, e.MontantPaye)));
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

        return idsCrees;
    }
}
