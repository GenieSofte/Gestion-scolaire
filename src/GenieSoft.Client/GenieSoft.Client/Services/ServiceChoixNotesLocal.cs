using System;
using System.Collections.Generic;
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

/// <summary>Implémentation locale (SQLite) d'<see cref="IChoixNotesRepository"/> (RAPPORT.md §120). Neutraliser ou rétablir une note écrit
/// une entrée du journal des notes (<see cref="JournalAuditNotes"/>, action « neutralisation » ou « retablissement », avec le motif) dans la
/// même sauvegarde que le changement ; annuler ou rétablir une évaluation écrit le Journal d'audit. Droits : voir l'interface.</summary>
public sealed class ServiceChoixNotesLocal : IChoixNotesRepository
{
    public async Task NeutraliserNoteAsync(Guid noteId, string motif, CancellationToken ct, string? motDePasse = null)
    {
        var par = ExigerUtilisateur("neutraliser la note");

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        var (note, evaluation) = await ObtenirNoteAsync(contexte, noteId, etablissementId, ct);
        ExigerDroitSurNote(evaluation, "neutraliser une note");
        await ExigerMotDePasseSiVerrouilleeAsync(contexte, motDePasse, evaluation, "Neutralisation d'une note", ct);

        var maintenant = DateTime.UtcNow;
        note.Neutraliser(motif, par, maintenant);
        contexte.JournalAuditNotes.Add(new JournalAuditNotes(
            etablissementId, note.Id, ActionsJournalNotes.Neutralisation, par, maintenant, note.Valeur, note.Valeur, note.MotifNeutralisation));
        await contexte.SaveChangesAsync(ct);
    }

    public async Task RetablirNoteAsync(Guid noteId, CancellationToken ct, string? motDePasse = null)
    {
        var par = ExigerUtilisateur("rétablir la note");

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        var (note, evaluation) = await ObtenirNoteAsync(contexte, noteId, etablissementId, ct);
        ExigerDroitSurNote(evaluation, "rétablir une note");
        await ExigerMotDePasseSiVerrouilleeAsync(contexte, motDePasse, evaluation, "Rétablissement d'une note", ct);

        var maintenant = DateTime.UtcNow;
        var motifInitial = note.MotifNeutralisation;
        note.Retablir(par, maintenant);
        var motifJournal = motifInitial is null ? null : $"Neutralisation levée (motif initial : {motifInitial})";
        if (motifJournal is { Length: > ReglesNote.LongueurMotifMax })
        {
            motifJournal = motifJournal[..ReglesNote.LongueurMotifMax];
        }

        contexte.JournalAuditNotes.Add(new JournalAuditNotes(
            etablissementId, note.Id, ActionsJournalNotes.Retablissement, par, maintenant, note.Valeur, note.Valeur, motifJournal));
        await contexte.SaveChangesAsync(ct);
    }

    public async Task AnnulerEvaluationAsync(Guid evaluationId, string motif, CancellationToken ct, string? motDePasse = null)
    {
        var par = ExigerUtilisateur("annuler l'évaluation");

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        var evaluation = await ObtenirEvaluationAsync(contexte, evaluationId, etablissementId, ct);
        ExigerDroitSurEvaluation(evaluation, "annuler une évaluation");
        await ExigerMotDePasseSiVerrouilleeAsync(contexte, motDePasse, evaluation, "Annulation de l'évaluation", ct);

        evaluation.Annuler(motif, par, DateTime.UtcNow);
        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Annulation, nameof(Evaluation), evaluation.Id,
            new Dictionary<string, object?> { ["Evaluation"] = evaluation.Nom, ["Motif"] = evaluation.MotifAnnulation },
            new Dictionary<string, object?> { ["Evaluation"] = evaluation.Nom, ["Annulee"] = false }, ModulesAudit.Notes);
        await contexte.SaveChangesAsync(ct);
    }

    public async Task RetablirEvaluationAsync(Guid evaluationId, CancellationToken ct, string? motDePasse = null)
    {
        ExigerUtilisateur("rétablir l'évaluation");

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        var evaluation = await ObtenirEvaluationAsync(contexte, evaluationId, etablissementId, ct);
        ExigerDroitSurEvaluation(evaluation, "rétablir une évaluation");
        await ExigerMotDePasseSiVerrouilleeAsync(contexte, motDePasse, evaluation, "Rétablissement de l'évaluation", ct);

        var motifInitial = evaluation.MotifAnnulation;
        evaluation.Retablir(DateTime.UtcNow);
        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Restauration, nameof(Evaluation), evaluation.Id,
            new Dictionary<string, object?> { ["Evaluation"] = evaluation.Nom, ["Annulee"] = false },
            new Dictionary<string, object?> { ["Evaluation"] = evaluation.Nom, ["Motif"] = motifInitial }, ModulesAudit.Notes);
        await contexte.SaveChangesAsync(ct);
    }

    /// <summary>Évaluation verrouillée : ses résultats sont officiels, le mot de passe retapé est exigé (RAPPORT.md §164).</summary>
    private static async Task ExigerMotDePasseSiVerrouilleeAsync(
        GenieSoftLocalDbContext contexte, string? motDePasse, Evaluation evaluation, string geste, CancellationToken ct)
    {
        if (evaluation.Statut == StatutEvaluation.Validee)
            await ServiceReouvertureEvaluationLocal.VerifierMotDePasseAsync(contexte, motDePasse, evaluation, geste, ct);
    }

    private static Guid ExigerUtilisateur(string action) =>
        SessionUtilisateur.UtilisateurId ?? throw new DomainException($"Aucun utilisateur connecté — impossible de {action}.");

    /// <summary>Avant le verrouillage, le droit de modifier une note suffit ; une fois l'évaluation verrouillée, seule la direction le peut.</summary>
    private static void ExigerDroitSurNote(Evaluation evaluation, string action)
    {
        if (evaluation.Statut == StatutEvaluation.Validee)
        {
            GardeDroits.Exiger(CodesPermission.EvaluationValider, "Une fois l'évaluation verrouillée, seule la direction peut neutraliser ou rétablir une note.");
        }
        else
        {
            GardeDroits.Exiger(CodesPermission.NoteModifier, GardeDroits.MessageRefus(action));
        }
    }

    /// <summary>La direction à tout moment ; l'enseignant (droit de modifier une évaluation) tant que l'évaluation est un brouillon.</summary>
    private static void ExigerDroitSurEvaluation(Evaluation evaluation, string action)
    {
        if (evaluation.Statut == StatutEvaluation.Brouillon)
        {
            if (!GardeDroits.AutoriseUnDe(CodesPermission.EvaluationModifier, CodesPermission.EvaluationValider))
            {
                throw new DomainException(GardeDroits.MessageRefus(action));
            }
        }
        else
        {
            GardeDroits.Exiger(CodesPermission.EvaluationValider, "Seule la direction peut annuler ou rétablir une évaluation soumise ou verrouillée.");
        }
    }

    private static async Task<(Note Note, Evaluation Evaluation)> ObtenirNoteAsync(GenieSoftLocalDbContext contexte, Guid noteId, Guid etablissementId, CancellationToken ct)
    {
        var note = await contexte.Notes.SingleOrDefaultAsync(n => n.Id == noteId && n.EtablissementId == etablissementId, ct)
            ?? throw new DomainException("Note introuvable.");
        var evaluation = await ObtenirEvaluationAsync(contexte, note.EvaluationId, etablissementId, ct);
        return (note, evaluation);
    }

    private static async Task<Evaluation> ObtenirEvaluationAsync(GenieSoftLocalDbContext contexte, Guid evaluationId, Guid etablissementId, CancellationToken ct) =>
        await contexte.Evaluations.SingleOrDefaultAsync(e => e.Id == evaluationId && e.EtablissementId == etablissementId, ct)
        ?? throw new DomainException("Évaluation introuvable.");
}
