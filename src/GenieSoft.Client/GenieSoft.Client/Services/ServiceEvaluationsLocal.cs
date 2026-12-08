using Microsoft.EntityFrameworkCore;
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

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'IEvaluationRepository. RAPPORT.md §109/§110 (lots 1D-1E-1F) : jusqu'ici cette voie ne contrôlait ni les droits (le serveur exige evaluation.creer / soumettre / valider, le poste rien),
/// ni les champs (barème, coefficient, date dans la période), et ne consignait rien dans le Journal d'audit. Désormais : droit exigé, mêmes règles du Domaine que le serveur (<see cref="ReglesEvaluation"/>), audit dans la
/// même sauvegarde, et <b>soumettre / valider sont idempotents</b> — une évaluation déjà soumise ou validée (autre poste synchronisé entre-temps, reprise après un échec) n'est plus refusée ni re-consignée.</summary>
public sealed class ServiceEvaluationsLocal : IEvaluationRepository
{
    public async Task<IReadOnlyList<EvaluationApiDto>> ObtenirEvaluationsAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalEvaluationRepository(contexte);
        var evaluations = await repository.ObtenirToutesAsync(ConfigurationClient.Actuelle.EtablissementId, ct);
        if (await PerimetreSession.ObtenirAsync(contexte, ct) is { } perimetre)
            evaluations = evaluations.Where(e => perimetre.PeutNoter(e.ClasseId, e.MatiereId)).ToList();

        return evaluations.Select(e => new EvaluationApiDto(
            e.Id, e.PeriodeId, e.ClasseId, e.MatiereId, e.EnseignantId, e.TypeEvaluationId,
            e.Nom, e.DateEvaluation, e.NoteMaximale, e.Coefficient, (StatutEvaluationApi)e.Statut, e.Annulee, e.MotifAnnulation)).ToList();
    }

    public async Task<Guid> CreerEvaluationAsync(CreerEvaluationApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.EvaluationCreer, GardeDroits.MessageRefus("créer une évaluation"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalEvaluationRepository(contexte);
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        await PerimetreSession.ExigerCoursAsync(contexte, requete.ClasseId, requete.MatiereId, ct);
        var periode = await new LocalPeriodeNotationRepository(contexte).ObtenirParIdAsync(requete.PeriodeId, etablissementId, ct)
            ?? throw new DomainException("Période de notation introuvable.");
        await CoherenceLocale.VerifierEvaluationAsync(contexte, requete.ClasseId, requete.MatiereId, requete.PeriodeId, ct);

        // Un barème ou un coefficient absent garde sa valeur par défaut (20 et 1), comme avant : seul un nombre fourni est borné.
        ReglesEvaluation.Valider(requete.Nom, requete.NoteMaximale ?? ReglesNote.BaremeParDefaut, requete.Coefficient ?? 1m, requete.DateEvaluation, periode.DateDebut, periode.DateFin).LeverSiInvalide();

        var nom = TexteNormalise.Nettoyer(requete.Nom);
        var evaluation = new Evaluation(
            etablissementId,
            requete.PeriodeId, requete.ClasseId, requete.MatiereId, requete.EnseignantId, requete.TypeEvaluationId,
            nom, requete.DateEvaluation, requete.NoteMaximale, requete.Coefficient);

        repository.Ajouter(evaluation);
        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Creation, nameof(Evaluation), evaluation.Id,
            new Dictionary<string, object?>
            {
                ["Evaluation"] = nom,
                ["Bareme"] = ReglesNote.FormaterNombre(requete.NoteMaximale ?? ReglesNote.BaremeParDefaut),
                ["Coefficient"] = ReglesNote.FormaterNombre(requete.Coefficient ?? 1m),
            },
            null, ModulesAudit.Notes);
        await contexte.SaveChangesAsync(ct);

        return evaluation.Id;
    }

    public async Task ModifierEvaluationAsync(Guid evaluationId, ModifierEvaluationApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.EvaluationModifier, GardeDroits.MessageRefus("modifier une évaluation"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalEvaluationRepository(contexte);
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        var evaluation = await repository.ObtenirParIdAsync(evaluationId, etablissementId, ct)
            ?? throw new DomainException("Évaluation introuvable.");
        await PerimetreSession.ExigerCoursAsync(contexte, evaluation.ClasseId, evaluation.MatiereId, ct);
        var periode = await new LocalPeriodeNotationRepository(contexte).ObtenirParIdAsync(evaluation.PeriodeId, etablissementId, ct);

        ReglesEvaluation.Valider(requete.Nom, requete.NoteMaximale ?? ReglesNote.BaremeParDefaut, requete.Coefficient ?? 1m, requete.DateEvaluation, periode?.DateDebut, periode?.DateFin).LeverSiInvalide();

        var ancienNom = evaluation.Nom;
        evaluation.Modifier(TexteNormalise.Nettoyer(requete.Nom), requete.DateEvaluation, requete.NoteMaximale, requete.Coefficient, DateTime.UtcNow);
        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Modification, nameof(Evaluation), evaluationId,
            new Dictionary<string, object?>
            {
                ["Evaluation"] = evaluation.Nom,
                ["Bareme"] = ReglesNote.FormaterNombre(requete.NoteMaximale ?? ReglesNote.BaremeParDefaut),
                ["Coefficient"] = ReglesNote.FormaterNombre(requete.Coefficient ?? 1m),
            },
            new Dictionary<string, object?> { ["Evaluation"] = ancienNom }, ModulesAudit.Notes);
        await contexte.SaveChangesAsync(ct);
    }

    public async Task SoumettreEvaluationAsync(Guid evaluationId, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.EvaluationSoumettre, GardeDroits.MessageRefus("soumettre une évaluation"));
        var soumisPar = SessionUtilisateur.UtilisateurId
            ?? throw new DomainException("Aucun utilisateur connecté — impossible de soumettre l'évaluation.");

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalEvaluationRepository(contexte);
        var evaluation = await repository.ObtenirParIdAsync(evaluationId, ConfigurationClient.Actuelle.EtablissementId, ct)
            ?? throw new DomainException("Évaluation introuvable.");
        await PerimetreSession.ExigerCoursAsync(contexte, evaluation.ClasseId, evaluation.MatiereId, ct);

        if (evaluation.Statut is StatutEvaluation.Soumise or StatutEvaluation.Validee)
        {
            // Déjà soumise (autre poste synchronisé entre-temps, ou reprise après un verrouillage interrompu) : rien à écrire ni à consigner.
            return;
        }

        evaluation.Soumettre(soumisPar, DateTime.UtcNow);
        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Soumission, nameof(Evaluation), evaluationId,
            new Dictionary<string, object?> { ["Evaluation"] = evaluation.Nom, ["Statut"] = "Soumise" },
            new Dictionary<string, object?> { ["Statut"] = "Brouillon" }, ModulesAudit.Notes);
        await contexte.SaveChangesAsync(ct);
    }

    public async Task ValiderEvaluationAsync(Guid evaluationId, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.EvaluationValider, GardeDroits.MessageRefus("valider une évaluation"));
        var validePar = SessionUtilisateur.UtilisateurId
            ?? throw new DomainException("Aucun utilisateur connecté — impossible de valider l'évaluation.");

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalEvaluationRepository(contexte);
        var evaluation = await repository.ObtenirParIdAsync(evaluationId, ConfigurationClient.Actuelle.EtablissementId, ct)
            ?? throw new DomainException("Évaluation introuvable.");

        if (evaluation.Statut == StatutEvaluation.Validee)
        {
            // Déjà validée (autre poste synchronisé entre-temps) : rien à écrire ni à consigner.
            return;
        }

        evaluation.Valider(validePar, DateTime.UtcNow);
        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Validation, nameof(Evaluation), evaluationId,
            new Dictionary<string, object?> { ["Evaluation"] = evaluation.Nom, ["Statut"] = "Validée" },
            new Dictionary<string, object?> { ["Statut"] = "Soumise" }, ModulesAudit.Notes);
        await contexte.SaveChangesAsync(ct);
    }
}
