using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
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

/// <summary>Un frais facultatif que l'élève peut encore prendre, au tarif de son niveau (Travail 4d).</summary>
public sealed record FraisDisponible(Guid TypeFraisId, string Nom, decimal Montant);

/// <summary>Finances, Travail 4c-4d : les actions sur les frais d'un élève, depuis sa fiche. Tout marche hors ligne, sauf le remboursement.
/// Rien n'est jamais supprimé : annuler un frais payé crée du crédit.</summary>
public interface IServiceFraisEleve
{
    Task ReduireAsync(Guid echeancierId, decimal? montant, decimal? pourcentage, string? motif, CancellationToken ct);

    Task ChangerEtatAsync(Guid echeancierId, EtatEcheancier cible, string? motif, CancellationToken ct);

    /// <summary>En ligne seulement : le serveur vérifie le crédit sous verrou.</summary>
    Task RembourserAsync(Guid eleveId, decimal montant, string? motif, CancellationToken ct);

    /// <summary>Le nombre et le total des frais obligatoires que l'élève devrait avoir et n'a pas (normalement 0, grâce au rattrapage).</summary>
    Task<(int Nombre, decimal Total)> ObligatoiresManquantsAsync(Guid eleveId, CancellationToken ct);

    Task<int> AppliquerObligatoiresAsync(Guid eleveId, CancellationToken ct);

    Task<IReadOnlyList<FraisDisponible>> DisponiblesAsync(Guid eleveId, CancellationToken ct);
}

public sealed class ServiceFraisEleveLocal : ServiceApiBase, IServiceFraisEleve
{
    public const string RefusReduire = "Accorder une réduction est réservé à la direction et à la comptabilité.";
    public const string RefusAnnuler = "Retirer un frais est réservé à la direction et à la comptabilité.";
    public const string RefusRembourser = "Rembourser le crédit est réservé à la direction et à la comptabilité.";
    public const string HorsLigne = "Un remboursement se fait avec une connexion internet : il fait sortir de l'argent de la caisse.";

    public async Task ReduireAsync(Guid echeancierId, decimal? montant, decimal? pourcentage, string? motif, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.FraisReduire, RefusReduire);
        await ModifierAsync(echeancierId, (frais, maintenant) =>
        {
            var fcfa = pourcentage is { } p ? Echeancier.ReductionDepuisPourcentage(frais.MontantTotal, p) : montant ?? 0m;
            frais.AccorderReduction(fcfa, pourcentage, motif, maintenant);
        }, ActionsAudit.Modification, ct);
    }

    public async Task ChangerEtatAsync(Guid echeancierId, EtatEcheancier cible, string? motif, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.FraisAnnuler, RefusAnnuler);
        var auteur = SessionUtilisateur.UtilisateurId;
        await ModifierAsync(echeancierId, (frais, maintenant) =>
        {
            switch (cible)
            {
                case EtatEcheancier.Annule: frais.Annuler(motif, auteur, maintenant); break;
                case EtatEcheancier.Exonere: frais.Exonerer(motif, auteur, maintenant); break;
                default: frais.Retablir(motif, auteur, maintenant); break;
            }
        }, cible == EtatEcheancier.Actif ? ActionsAudit.Restauration : ActionsAudit.Annulation, ct);
    }

    private static async Task ModifierAsync(Guid echeancierId, Action<Echeancier, DateTime> geste, string action, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var frais = await contexte.Echeanciers.FirstOrDefaultAsync(
                        e => e.Id == echeancierId && e.EtablissementId == ConfigurationClient.Actuelle.EtablissementId && !e.EstSupprime, ct)
                    ?? throw new DomainException("Ce frais est introuvable sur ce poste.");
        var avant = new Dictionary<string, object?> { ["NetDu"] = frais.NetDu, ["Etat"] = frais.Etat.ToString(), ["Reduction"] = frais.MontantReduction };
        geste(frais, DateTime.UtcNow);
        JournalAuditDecisions.Ajouter(contexte, action, nameof(Echeancier), frais.Id,
            new Dictionary<string, object?>
            {
                ["EleveId"] = frais.EleveId, ["NetDu"] = frais.NetDu, ["Etat"] = frais.Etat.ToString(), ["Reduction"] = frais.MontantReduction,
                ["Motif"] = action == ActionsAudit.Modification ? frais.MotifReduction : frais.MotifEtat,
            }, avant, ModulesAudit.Frais);
        await contexte.SaveChangesAsync(ct);
    }

    public async Task RembourserAsync(Guid eleveId, decimal montant, string? motif, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.FraisRembourser, RefusRembourser);
        if (string.IsNullOrWhiteSpace(motif)) throw new DomainException("Indiquez le motif : il sera conservé dans l'historique.");
        if (SessionUtilisateur.Jeton is null) throw new DomainException(HorsLigne);

        Guid modeId;
        await using (var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut())
        {
            // shortcut: rendu en espèces (premier mode « Esp… », sinon le premier) ; ajouter un choix du mode si une école rembourse autrement.
            var modes = await contexte.ModesPaiement.AsNoTracking().Where(m => !m.EstSupprime).ToListAsync(ct);
            modeId = (modes.FirstOrDefault(m => m.Libelle.StartsWith("Esp", StringComparison.OrdinalIgnoreCase)) ?? modes.FirstOrDefault())?.Id
                     ?? throw new DomainException("Aucun mode de paiement n'est défini : ajoutez-en un dans Paramètres.");
        }

        using var requete = CreerRequeteAuthentifiee(HttpMethod.Post, "api/remboursements");
        requete.Content = JsonContent.Create(new
        {
            EleveId = eleveId, Montant = montant, Motif = motif.Trim(), DateRemboursement = DateTime.UtcNow, ModePaiementId = modeId,
            NumeroPiece = $"RMB-{DateTime.Now:yyyyMMdd-HHmmss}",
        });
        HttpResponseMessage reponse;
        try
        {
            reponse = await Http.SendAsync(requete, ct);
        }
        catch (HttpRequestException)
        {
            throw new DomainException(HorsLigne);
        }

        using (reponse)
        {
            if (!reponse.IsSuccessStatusCode) throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct), (int)reponse.StatusCode);
        }
    }

    public async Task<(int Nombre, decimal Total)> ObligatoiresManquantsAsync(Guid eleveId, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        var inscriptions = await FacturationAutomatiqueLocale.InscriptionsActuellesAsync(contexte, etablissementId, [eleveId], ct);
        var frais = await FacturationAutomatiqueLocale.CalculerAsync(contexte, etablissementId, inscriptions, null, ct);
        return (frais.Count, FacturationAutomatique.Total(frais));
    }

    public async Task<int> AppliquerObligatoiresAsync(Guid eleveId, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.EcheancierCreer, GardeDroits.RefusParametrageFrais);
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        var inscriptions = await FacturationAutomatiqueLocale.InscriptionsActuellesAsync(contexte, etablissementId, [eleveId], ct);
        var crees = await FacturationAutomatiqueLocale.AppliquerAsync(contexte, etablissementId, inscriptions, "fiche élève", ct);
        await contexte.SaveChangesAsync(ct);
        return crees.Count;
    }

    public async Task<IReadOnlyList<FraisDisponible>> DisponiblesAsync(Guid eleveId, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        var inscriptions = await FacturationAutomatiqueLocale.InscriptionsActuellesAsync(contexte, etablissementId, [eleveId], ct);
        if (inscriptions.Count == 0) return [];
        var facultatifs = await contexte.TypesFrais.AsNoTracking()
            .Where(t => !t.EstSupprime && !t.Obligatoire && (t.EtablissementId == etablissementId || t.EtablissementId == null)).ToListAsync(ct);
        var resultat = new List<FraisDisponible>();
        foreach (var type in facultatifs.OrderBy(t => t.Nom, StringComparer.CurrentCultureIgnoreCase))
        {
            // Le même moteur que « Ajouter » : rien n'est proposé que l'élève a déjà ou que son niveau n'a pas au tarif.
            var frais = await FacturationAutomatiqueLocale.CalculerAsync(contexte, etablissementId, inscriptions, type.Id, ct);
            if (frais.Count > 0) resultat.Add(new FraisDisponible(type.Id, type.Nom, FacturationAutomatique.Total(frais)));
        }

        return resultat;
    }
}
