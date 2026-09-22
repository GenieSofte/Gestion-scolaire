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

/// <summary>Implémentation locale (SQLite) d'IEvaluationRepository.</summary>
public sealed class ServiceEvaluationsLocal : IEvaluationRepository
{
    public async Task<IReadOnlyList<EvaluationApiDto>> ObtenirEvaluationsAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalEvaluationRepository(contexte);
        var evaluations = await repository.ObtenirToutesAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return evaluations.Select(e => new EvaluationApiDto(
            e.Id, e.PeriodeId, e.ClasseId, e.MatiereId, e.EnseignantId, e.TypeEvaluationId,
            e.Nom, e.DateEvaluation, e.NoteMaximale, e.Coefficient, (StatutEvaluationApi)e.Statut)).ToList();
    }

    public async Task<Guid> CreerEvaluationAsync(CreerEvaluationApiRequest requete, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalEvaluationRepository(contexte);
        var evaluation = new Evaluation(
            ConfigurationClient.Actuelle.EtablissementId,
            requete.PeriodeId, requete.ClasseId, requete.MatiereId, requete.EnseignantId, requete.TypeEvaluationId,
            requete.Nom, requete.DateEvaluation, requete.NoteMaximale, requete.Coefficient);

        repository.Ajouter(evaluation);
        await contexte.SaveChangesAsync(ct);

        return evaluation.Id;
    }

    public async Task ModifierEvaluationAsync(Guid evaluationId, ModifierEvaluationApiRequest requete, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalEvaluationRepository(contexte);
        var evaluation = await repository.ObtenirParIdAsync(evaluationId, ConfigurationClient.Actuelle.EtablissementId, ct)
            ?? throw new DomainException("Évaluation introuvable.");

        evaluation.Modifier(requete.Nom, requete.DateEvaluation, requete.NoteMaximale, requete.Coefficient, DateTime.UtcNow);
        await contexte.SaveChangesAsync(ct);
    }

    public async Task SoumettreEvaluationAsync(Guid evaluationId, CancellationToken ct)
    {
        var soumisPar = SessionUtilisateur.UtilisateurId
            ?? throw new DomainException("Aucun utilisateur connecté — impossible de soumettre l'évaluation.");

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalEvaluationRepository(contexte);
        var evaluation = await repository.ObtenirParIdAsync(evaluationId, ConfigurationClient.Actuelle.EtablissementId, ct)
            ?? throw new DomainException("Évaluation introuvable.");

        evaluation.Soumettre(soumisPar, DateTime.UtcNow);
        await contexte.SaveChangesAsync(ct);
    }

    public async Task ValiderEvaluationAsync(Guid evaluationId, CancellationToken ct)
    {
        var validePar = SessionUtilisateur.UtilisateurId
            ?? throw new DomainException("Aucun utilisateur connecté — impossible de valider l'évaluation.");

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalEvaluationRepository(contexte);
        var evaluation = await repository.ObtenirParIdAsync(evaluationId, ConfigurationClient.Actuelle.EtablissementId, ct)
            ?? throw new DomainException("Évaluation introuvable.");

        evaluation.Valider(validePar, DateTime.UtcNow);
        await contexte.SaveChangesAsync(ct);
    }
}
