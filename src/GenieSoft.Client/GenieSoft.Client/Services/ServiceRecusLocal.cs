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

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'IRecuRepository, en remplacement de ServiceRecus (HTTP) — premier
/// écran (Documents) à avoir besoin d'une lecture des reçus, LocalRecuRepository n'était jusqu'ici composé
/// qu'en interne par ServicePaiementsLocal.</summary>
public sealed class ServiceRecusLocal : IRecuRepository
{
    public async Task<IReadOnlyList<RecuApiDto>> ObtenirRecusAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalRecuRepository(contexte);
        var recus = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return recus.Select(r => new RecuApiDto(
            r.Id, r.NumeroRecu, r.EleveId, r.PaiementId, r.Montant, r.Motif, r.DateEmission,
            r.EmisPar, r.Annule, r.MotifAnnulation)).ToList();
    }

    /// <summary>Numéro de l'avis d'annulation, dérivé du reçu : stable et sans collision entre postes.</summary>
    public static string NumeroAvisAnnulation(string numeroRecu) => $"AN-{numeroRecu.Trim()}";

    public const int MotifMin = 5;
    public const int MotifMax = 250;

    public static string? ValiderMotif(string? motif) => (motif?.Trim().Length ?? 0) switch
    {
        0 => "Indiquez le motif de l'annulation.",
        < MotifMin => $"Le motif doit faire au moins {MotifMin} caractères.",
        > MotifMax => $"Le motif ne peut pas dépasser {MotifMax} caractères.",
        _ => null,
    };

    public async Task<string> AnnulerRecuAsync(Guid recuId, string motif, string motDePasse, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.RecuAnnuler, GardeDroits.MessageRefus("annuler un reçu"));
        if (ValiderMotif(motif) is { } erreur) throw new DomainException(erreur);

        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var recu = await new LocalRecuRepository(contexte).ObtenirParIdAsync(recuId, etablissementId, ct)
            ?? throw new DomainException("Ce reçu est introuvable sur ce poste.");
        if (recu.Annule) throw new DomainException($"Le reçu {recu.NumeroRecu} est déjà annulé.");

        await ServiceReouvertureEvaluationLocal.VerifierMotDePasseAsync(contexte, motDePasse, nameof(Recu), recu.Id, "Recu", recu.NumeroRecu,
            "Annulation du reçu", ModulesAudit.Recu, ct);

        var maintenant = DateTime.UtcNow;
        var paiements = new LocalPaiementRepository(contexte);
        var echeanciers = new LocalEcheancierRepository(contexte);
        var lignes = (await paiements.ObtenirTousAsync(etablissementId, ct))
            .Where(p => !p.EstSupprime && (p.RecuId == recu.Id || p.Id == recu.PaiementId)).ToList();

        recu.Annuler(motif.Trim(), maintenant);
        foreach (var groupe in lignes.GroupBy(p => p.EcheancierId))
        {
            var echeancier = await echeanciers.ObtenirParIdAsync(groupe.Key, etablissementId, ct);
            // Le reçu annulé n'est pas encore enregistré : ses lignes comptent encore dans la somme.
            echeancier?.RecalculerPaiements(Math.Max(0m,
                await paiements.SommeValideParEcheancierAsync(groupe.Key, etablissementId, ct) - groupe.Sum(p => p.Montant)), maintenant);
        }

        var echeanciersEleve = (await echeanciers.ObtenirTousAsync(etablissementId, ct)).Where(e => e.EleveId == recu.EleveId).ToList();
        if (CreditEleve.Disponible(echeanciersEleve, await paiements.SommeRembourseeParEleveAsync(recu.EleveId, etablissementId, ct)) < 0)
            throw new DomainException("Cet élève a déjà été remboursé de ce paiement : le reçu ne peut plus être annulé.");

        var (totalDu, totalPaye, soldeRestant) = SituationPaiement.Totaux(echeanciersEleve.Where(e => !e.EstSupprime).Select(e => (e.NetDu, e.MontantPaye)));
        var statut = totalDu == 0m || totalPaye == 0m
            ? StatutPaiementEleve.AJour
            : totalPaye >= totalDu ? StatutPaiementEleve.Solde : StatutPaiementEleve.Partiel;
        var syntheses = new LocalSyntheseFinanciereEleveRepository(contexte);
        (await syntheses.ObtenirTousAsync(etablissementId, ct)).FirstOrDefault(s => s.EleveId == recu.EleveId)
            ?.Recalculer(totalDu, totalPaye, soldeRestant, statut, maintenant);

        var avis = NumeroAvisAnnulation(recu.NumeroRecu);
        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Annulation, nameof(Recu), recu.Id,
            new Dictionary<string, object?> { ["NumeroRecu"] = recu.NumeroRecu, ["Avis"] = avis, ["Montant"] = recu.Montant, ["MotifAnnulation"] = motif.Trim(), ["Lignes"] = lignes.Count },
            null, ModulesAudit.Recu);

        await contexte.SaveChangesAsync(ct);
        return avis;
    }
}
