using GenieSoft.Api.Authorization;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.Presences.Commands.CreerPresence;
using GenieSoft.Application.Presences.Commands.JustifierPresence;
using GenieSoft.Application.Presences.Commands.ModifierPresence;
using GenieSoft.Application.Presences.Queries.ObtenirHistoriquePresence;
using GenieSoft.Application.Presences.Queries.ObtenirPresences;
using GenieSoft.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Gère les présences et absences des élèves en classe.</summary>
[ApiController]
[Route("api/presences")]
public sealed class PresencesController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    /// <summary>Initialise une nouvelle instance de <see cref="PresencesController"/>.</summary>
    public PresencesController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    /// <summary>Liste les présences de l'établissement courant. Requiert la permission de consultation.</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>La liste des présences correspondantes.</returns>
    [HttpGet]
    [RequierPermission("presence.consulter")]
    public async Task<ActionResult<IReadOnlyList<PresenceDto>>> ObtenirListe(CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new ObtenirPresencesQuery(_utilisateurCourant.EtablissementId!.Value), ct);
        return Ok(resultat);
    }

    /// <summary>Enregistre une présence ou absence pour un élève dans une classe à une date donnée. Retourne 404 si l'élève ou la classe n'existe pas dans l'établissement courant. Requiert la permission de création.</summary>
    /// <param name="requete">Les données de la présence à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'identifiant de la présence créée.</returns>
    [HttpPost]
    [RequierPermission("presence.creer")]
    public async Task<ActionResult<Guid>> Creer(CreerPresenceRequeteApi requete, CancellationToken ct)
    {
        var commande = new CreerPresenceCommand(
            _utilisateurCourant.EtablissementId!.Value, requete.EleveId, requete.ClasseId, requete.Date,
            requete.Statut, requete.MotifAbsenceId, _utilisateurCourant.UtilisateurId!.Value, requete.MatiereId);
        var id = await _mediateur.Send(commande, ct);
        return CreatedAtAction(nameof(ObtenirListe), new { id }, id);
    }

    /// <summary>Modifie le statut de présence (et le motif d'absence) d'une présence déjà enregistrée. Retourne 404 si la présence n'existe pas dans l'établissement courant. Requiert la permission de modification.</summary>
    /// <param name="id">Identifiant de la présence à modifier.</param>
    /// <param name="requete">Le nouveau statut de présence et le motif d'absence associé.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    [HttpPut("{id:guid}")]
    [RequierPermission("presence.modifier")]
    public async Task<IActionResult> Modifier(Guid id, ModifierPresenceRequeteApi requete, CancellationToken ct)
    {
        var commande = new ModifierPresenceCommand(
            _utilisateurCourant.EtablissementId!.Value, id, requete.Statut, requete.MotifAbsenceId, _utilisateurCourant.UtilisateurId);
        await _mediateur.Send(commande, ct);
        return NoContent();
    }

    /// <summary>Justifie ou modifie le statut de justification d'une absence. Retourne 404 si la présence n'existe pas dans l'établissement courant. Requiert la permission de justification.</summary>
    /// <param name="id">Identifiant de la présence à justifier.</param>
    /// <param name="requete">Le nouveau statut de justification.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    [HttpPost("{id:guid}/justifier")]
    [RequierPermission("presence.justifier")]
    public async Task<IActionResult> Justifier(Guid id, JustifierPresenceRequeteApi requete, CancellationToken ct)
    {
        var commande = new JustifierPresenceCommand(
            _utilisateurCourant.EtablissementId!.Value, id, requete.NouveauStatut, _utilisateurCourant.UtilisateurId);
        await _mediateur.Send(commande, ct);
        return NoContent();
    }

    /// <summary>Historique des créations/modifications/justifications d'une présence, le plus récent
    /// d'abord — traçabilité complète pour le registre des absences. Retourne 404 si la présence
    /// n'existe pas dans l'établissement courant. Requiert la permission de consultation.</summary>
    /// <param name="id">Identifiant de la présence.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    [HttpGet("{id:guid}/historique")]
    [RequierPermission("presence.consulter")]
    public async Task<ActionResult<IReadOnlyList<HistoriquePresenceDto>>> ObtenirHistorique(Guid id, CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new ObtenirHistoriquePresenceQuery(_utilisateurCourant.EtablissementId!.Value, id), ct);
        return Ok(resultat);
    }
}

/// <summary>Corps de la requête pour créer une présence.</summary>
/// <param name="EleveId">Identifiant de l'élève concerné.</param>
/// <param name="ClasseId">Identifiant de la classe concernée.</param>
/// <param name="Date">Date de la présence.</param>
/// <param name="Statut">Statut de présence (présent, absent, retard, etc.).</param>
/// <param name="MotifAbsenceId">Identifiant du motif d'absence (optionnel).</param>
/// <param name="MatiereId">Identifiant du cours/matière concerné (optionnel).</param>
public sealed record CreerPresenceRequeteApi(Guid EleveId, Guid ClasseId, DateTime Date, StatutPresence Statut, Guid? MotifAbsenceId, Guid? MatiereId = null);

/// <summary>Corps de la requête pour modifier une présence déjà enregistrée.</summary>
/// <param name="Statut">Nouveau statut de présence (présent, absent, retard, etc.).</param>
/// <param name="MotifAbsenceId">Identifiant du motif d'absence (optionnel).</param>
public sealed record ModifierPresenceRequeteApi(StatutPresence Statut, Guid? MotifAbsenceId);

/// <summary>Corps de la requête pour justifier une présence.</summary>
/// <param name="NouveauStatut">Nouveau statut de justification de l'absence.</param>
public sealed record JustifierPresenceRequeteApi(StatutJustification NouveauStatut);
