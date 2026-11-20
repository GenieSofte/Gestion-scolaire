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
    public const string MessageMotDePasseIncorrect = "Mot de passe incorrect. L'évaluation reste verrouillée.";
    public const string MessageCompteBloque = "Trop d'essais : votre compte est bloqué quelques minutes. L'évaluation reste verrouillée.";

    public async Task RouvrirAsync(Guid evaluationId, string motDePasse, string motif, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.EvaluationValider, GardeDroits.MessageRefus("rouvrir une évaluation verrouillée"));
        var utilisateurId = SessionUtilisateur.UtilisateurId
            ?? throw new DomainException("Aucun utilisateur connecté : impossible de rouvrir l'évaluation.");
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var utilisateur = await new LocalUtilisateurRepository(contexte).ObtenirParIdAsync(utilisateurId, etablissementId, ct)
            ?? throw new DomainException("Votre compte est introuvable sur ce poste.");
        var evaluation = await new LocalEvaluationRepository(contexte).ObtenirParIdAsync(evaluationId, etablissementId, ct)
            ?? throw new DomainException("Évaluation introuvable.");
        var maintenant = DateTime.UtcNow;

        if (utilisateur.EstVerrouille(maintenant))
            throw new DomainException(MessageCompteBloque);

        if (string.IsNullOrEmpty(motDePasse) || !new LocalPasswordHasher().Verifier(motDePasse, utilisateur.MotDePasseHash))
        {
            utilisateur.EnregistrerEchecConnexion(maintenant, PolitiqueVerrouillageCompte.SeuilTentatives, PolitiqueVerrouillageCompte.DureeVerrouillage);
            JournalAuditDecisions.Ajouter(contexte, ActionsAudit.ReouvertureRefusee, nameof(Evaluation), evaluationId,
                new Dictionary<string, object?> { ["Evaluation"] = evaluation.Nom, ["Raison"] = "Mot de passe incorrect" }, null, ModulesAudit.Notes);
            await contexte.SaveChangesAsync(ct);
            throw new DomainException(utilisateur.EstVerrouille(maintenant) ? MessageCompteBloque : MessageMotDePasseIncorrect);
        }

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
}
