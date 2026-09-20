using GenieSoft.Api.Authorization;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.Evaluations.Commands.CreerEvaluation;
using GenieSoft.Application.Evaluations.Commands.ModifierEvaluation;
using GenieSoft.Application.Evaluations.Commands.SoumettreEvaluation;
using GenieSoft.Application.Evaluations.Commands.ValiderEvaluation;
using GenieSoft.Application.Evaluations.Queries.ObtenirEvaluations;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Gère les évaluations et les notes des élèves, incluant la soumission et validation des résultats.</summary>
[ApiController]
[Route("api/evaluations")]
public sealed class EvaluationsController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    /// <summary>Initialise une nouvelle instance de <see cref="EvaluationsController"/>.</summary>
    public EvaluationsController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    /// <summary>Liste les évaluations de l'établissement courant. Requiert la permission "evaluation.consulter".</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>La liste des évaluations correspondantes.</returns>
    [HttpGet]
    [RequierPermission("evaluation.consulter")]
    public async Task<ActionResult<IReadOnlyList<EvaluationDto>>> ObtenirListe(CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new ObtenirEvaluationsQuery(_utilisateurCourant.EtablissementId!.Value), ct);
        return Ok(resultat);
    }

    /// <summary>Crée une nouvelle évaluation pour une classe et une matière. Requiert la permission "evaluation.creer".</summary>
    /// <param name="requete">Les données de l'évaluation à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'identifiant de l'évaluation créée.</returns>
    [HttpPost]
    [RequierPermission("evaluation.creer")]
    public async Task<ActionResult<Guid>> Creer(CreerEvaluationRequeteApi requete, CancellationToken ct)
    {
        var commande = new CreerEvaluationCommand(_utilisateurCourant.EtablissementId!.Value, requete.PeriodeId, requete.ClasseId,
            requete.MatiereId, requete.EnseignantId, requete.TypeEvaluationId, requete.Nom, requete.DateEvaluation,
            requete.NoteMaximale, requete.Coefficient);
        var id = await _mediateur.Send(commande, ct);
        return CreatedAtAction(nameof(ObtenirListe), new { id }, id);
    }

    /// <summary>Modifie le nom, la date, la note maximale et le coefficient d'une évaluation en brouillon. Requiert la permission "evaluation.modifier".</summary>
    /// <param name="id">Identifiant de l'évaluation à modifier.</param>
    /// <param name="requete">Les nouvelles données de l'évaluation.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    [HttpPut("{id:guid}")]
    [RequierPermission("evaluation.modifier")]
    public async Task<IActionResult> Modifier(Guid id, ModifierEvaluationRequeteApi requete, CancellationToken ct)
    {
        var commande = new ModifierEvaluationCommand(
            _utilisateurCourant.EtablissementId!.Value, id, requete.Nom, requete.DateEvaluation, requete.NoteMaximale, requete.Coefficient);
        await _mediateur.Send(commande, ct);
        return NoContent();
    }

    /// <summary>Soumet une évaluation pour finalization. Retourne 404 si l'évaluation n'existe pas dans l'établissement courant. Requiert la permission "evaluation.soumettre".</summary>
    /// <param name="id">Identifiant de l'évaluation à soumettre.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>Pas de contenu en cas de succès.</returns>
    [HttpPost("{id:guid}/soumettre")]
    [RequierPermission("evaluation.soumettre")]
    public async Task<IActionResult> Soumettre(Guid id, CancellationToken ct)
    {
        await _mediateur.Send(new SoumettreEvaluationCommand(_utilisateurCourant.EtablissementId!.Value, id, _utilisateurCourant.UtilisateurId!.Value), ct);
        return NoContent();
    }

    /// <summary>Valide une évaluation soumise. Retourne 404 si l'évaluation n'existe pas dans l'établissement courant. Requiert la permission "evaluation.valider".</summary>
    /// <param name="id">Identifiant de l'évaluation à valider.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>Pas de contenu en cas de succès.</returns>
    [HttpPost("{id:guid}/valider")]
    [RequierPermission("evaluation.valider")]
    public async Task<IActionResult> Valider(Guid id, CancellationToken ct)
    {
        await _mediateur.Send(new ValiderEvaluationCommand(_utilisateurCourant.EtablissementId!.Value, id, _utilisateurCourant.UtilisateurId!.Value), ct);
        return NoContent();
    }
}

/// <summary>Corps de la requête pour créer une évaluation.</summary>
/// <param name="PeriodeId">Identifiant de la période d'évaluation.</param>
/// <param name="ClasseId">Identifiant de la classe évaluée.</param>
/// <param name="MatiereId">Identifiant de la matière évaluée.</param>
/// <param name="EnseignantId">Identifiant de l'enseignant responsable de l'évaluation.</param>
/// <param name="TypeEvaluationId">Identifiant du type d'évaluation.</param>
/// <param name="Nom">Nom ou description de l'évaluation.</param>
/// <param name="DateEvaluation">Date de l'évaluation.</param>
/// <param name="NoteMaximale">Note maximale possible (optionnelle).</param>
/// <param name="Coefficient">Coefficient de pondération de l'évaluation (optionnel).</param>
public sealed record CreerEvaluationRequeteApi(Guid PeriodeId, Guid ClasseId, Guid MatiereId, Guid EnseignantId, Guid TypeEvaluationId,
    string Nom, DateTime DateEvaluation, decimal? NoteMaximale, decimal? Coefficient);

/// <summary>Corps de la requête pour modifier une évaluation existante.</summary>
/// <param name="Nom">Nom ou description de l'évaluation.</param>
/// <param name="DateEvaluation">Date de l'évaluation.</param>
/// <param name="NoteMaximale">Note maximale possible (optionnelle).</param>
/// <param name="Coefficient">Coefficient de pondération de l'évaluation (optionnel).</param>
public sealed record ModifierEvaluationRequeteApi(string Nom, DateTime DateEvaluation, decimal? NoteMaximale, decimal? Coefficient);
