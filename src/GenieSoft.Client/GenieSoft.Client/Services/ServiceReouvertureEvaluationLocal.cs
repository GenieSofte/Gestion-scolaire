using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Regles;

namespace GenieSoft.Client.Services;

/// <summary>Rouvre une évaluation verrouillée pour corriger une erreur (RAPPORT.md §162).</summary>
public interface IServiceReouvertureEvaluation
{
    Task RouvrirAsync(Guid evaluationId, string motDePasse, string motif, CancellationToken ct);
}

/// <summary>Réservé à qui peut valider (administration, direction), et seulement après avoir RETAPÉ son mot de passe : un poste resté
/// ouvert ne suffit pas. Un mauvais mot de passe compte comme un échec de connexion (5 essais, puis compte bloqué) et reste au journal.
/// Pas d'autorisation par le mot de passe d'un tiers sur le poste d'un enseignant : le serveur ne pourrait pas la vérifier et refuserait la
/// réouverture à la synchronisation (PousserChangementsHandler.VerifierCycleEvaluation exige evaluation.valider du compte qui pousse).</summary>
public sealed class ServiceReouvertureEvaluationLocal : IServiceReouvertureEvaluation
{
    public const string MessageMotDePasseIncorrect = "Mot de passe incorrect : rien n'a été modifié.";
    public const string MessageCompteBloque = "Trop d'essais : votre compte est bloqué quelques minutes. Rien n'a été modifié.";

    public async Task RouvrirAsync(Guid evaluationId, string motDePasse, string motif, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.EvaluationValider, GardeDroits.MessageRefus("rouvrir une évaluation verrouillée"));
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var evaluation = await new LocalEvaluationRepository(contexte).ObtenirParIdAsync(evaluationId, etablissementId, ct)
            ?? throw new DomainException("Évaluation introuvable.");
        var utilisateur = await VerifierMotDePasseAsync(contexte, motDePasse, evaluation, "Réouverture pour correction", ct);
        var maintenant = DateTime.UtcNow;

        evaluation.Rouvrir(motif, maintenant);
        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Reouverture, nameof(Evaluation), evaluationId,
            new Dictionary<string, object?>
            {
                ["Evaluation"] = evaluation.Nom,
                ["Statut"] = "Brouillon (rouverte pour correction)",
                ["Motif"] = TexteNormalise.Nettoyer(motif),
                ["AutorisePar"] = utilisateur.NomComplet,
                ["MotDePasse"] = "retapé et vérifié",
            },
            new Dictionary<string, object?> { ["Statut"] = "Validée" }, ModulesAudit.Notes);
        await contexte.SaveChangesAsync(ct);
    }

    /// <summary>Mot de passe du compte connecté, RETAPÉ, exigé pour tout geste qui change les résultats officiels d'une évaluation
    /// verrouillée (RAPPORT.md §162, §164) : la réouverture, l'annulation et le rétablissement de l'évaluation, la neutralisation et le
    /// rétablissement d'une note. Un poste resté ouvert ne suffit pas. Un mauvais mot de passe compte comme un échec de connexion
    /// (5 essais, puis compte bloqué), est noté au journal d'audit avec le geste tenté, et RIEN n'est modifié ; un bon mot de passe
    /// remet le compteur à zéro. Renvoie le compte vérifié (son nom va au journal du geste).</summary>
    public static Task<Utilisateur> VerifierMotDePasseAsync(
        GenieSoftLocalDbContext contexte, string? motDePasse, Evaluation evaluation, string geste, CancellationToken ct) =>
        VerifierMotDePasseAsync(contexte, motDePasse, nameof(Evaluation), evaluation.Id, "Evaluation", evaluation.Nom, geste, ModulesAudit.Notes, ct);

    /// <summary>Même vérification pour tout geste officiel (Travail 16 : annulation d'un reçu).</summary>
    public static async Task<Utilisateur> VerifierMotDePasseAsync(
        GenieSoftLocalDbContext contexte, string? motDePasse, string entite, Guid entiteId, string cleLibelle, string libelle,
        string geste, string module, CancellationToken ct)
    {
        var utilisateurId = SessionUtilisateur.UtilisateurId
            ?? throw new DomainException("Aucun utilisateur connecté : geste impossible.");
        var utilisateur = await new LocalUtilisateurRepository(contexte).ObtenirParIdAsync(utilisateurId, ConfigurationClient.Actuelle.EtablissementId, ct)
            ?? throw new DomainException("Votre compte est introuvable sur ce poste.");
        var maintenant = DateTime.UtcNow;

        if (!utilisateur.Actif)
            throw new DomainException("Ce compte a été désactivé : rien n'a été modifié.");
        if (utilisateur.EstVerrouille(maintenant))
            throw new DomainException(MessageCompteBloque);

        if (string.IsNullOrEmpty(motDePasse) || !new LocalPasswordHasher().Verifier(motDePasse, utilisateur.MotDePasseHash))
        {
            utilisateur.EnregistrerEchecConnexion(maintenant, PolitiqueVerrouillageCompte.SeuilTentatives, PolitiqueVerrouillageCompte.DureeVerrouillage);
            JournalAuditDecisions.Ajouter(contexte, ActionsAudit.ReouvertureRefusee, entite, entiteId,
                new Dictionary<string, object?> { [cleLibelle] = libelle, ["Geste"] = geste, ["Raison"] = "Mot de passe incorrect" }, null, module);
            await contexte.SaveChangesAsync(ct); // seuls le compteur et la trace sont enregistrés
            throw new DomainException(utilisateur.EstVerrouille(maintenant) ? MessageCompteBloque : MessageMotDePasseIncorrect);
        }

        // Mot de passe juste : les essais ratés sont remis à zéro, comme à la connexion (sinon une faute demain bloquerait le compte).
        if (utilisateur.TentativesEchec > 0) utilisateur.EnregistrerConnexionReussie(maintenant);
        return utilisateur;
    }
}
