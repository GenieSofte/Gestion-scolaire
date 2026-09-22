using GenieSoft.Api.Authorization;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.Notes.Commands.CreerNote;
using GenieSoft.Application.Notes.Commands.EnregistrerNotesLot;
using GenieSoft.Application.Notes.Commands.ModifierNote;
using GenieSoft.Application.Notes.Queries.ObtenirNotes;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Gère les notes des élèves pour les évaluations scolaires.</summary>
[ApiController]
[Route("api/notes")]
public sealed class NotesController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    /// <summary>Initialise une nouvelle instance de <see cref="NotesController"/>.</summary>
    public NotesController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    /// <summary>Liste les notes de l'établissement courant. Requiert la permission de consultation.</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>La liste des notes correspondantes.</returns>
    [HttpGet]
    [RequierPermission("note.consulter")]
    public async Task<ActionResult<IReadOnlyList<NoteDto>>> ObtenirListe(CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new ObtenirNotesQuery(_utilisateurCourant.EtablissementId!.Value), ct);
        return Ok(resultat);
    }

    /// <summary>Enregistre une nouvelle note pour un élève dans une évaluation. Retourne 404 si l'élève ou l'évaluation n'existe pas dans l'établissement courant. Requiert la permission de création.</summary>
    /// <param name="requete">Les données de la note à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'identifiant de la note créée.</returns>
    [HttpPost]
    [RequierPermission("note.creer")]
    public async Task<ActionResult<Guid>> Creer(CreerNoteRequeteApi requete, CancellationToken ct)
    {
        var commande = new CreerNoteCommand(_utilisateurCourant.EtablissementId!.Value, requete.EvaluationId, requete.EleveId,
            requete.Valeur, requete.Absent, _utilisateurCourant.UtilisateurId!.Value);
        var id = await _mediateur.Send(commande, ct);
        return CreatedAtAction(nameof(ObtenirListe), new { id }, id);
    }

    /// <summary>Enregistre plusieurs notes en une seule opération (grille de saisie). Requiert la permission "note.creer".</summary>
    /// <param name="requete">La liste des notes à créer ou mettre à jour.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    [HttpPost("lot")]
    [RequierPermission("note.creer")]
    public async Task<IActionResult> EnregistrerLot(EnregistrerNotesLotRequeteApi requete, CancellationToken ct)
    {
        var items = requete.Notes
            .Select(n => new NoteLotItem(n.EvaluationId, n.EleveId, n.Valeur, n.Absent))
            .ToList();
        var commande = new EnregistrerNotesLotCommand(_utilisateurCourant.EtablissementId!.Value, items, _utilisateurCourant.UtilisateurId!.Value);
        await _mediateur.Send(commande, ct);
        return NoContent();
    }

    /// <summary>Modifie une note existante. Retourne 404 si la note n'existe pas dans l'établissement courant. Requiert la permission de modification.</summary>
    /// <param name="id">Identifiant de la note à modifier.</param>
    /// <param name="requete">Les données actualisées de la note.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    [HttpPost("{id:guid}/modifier")]
    [RequierPermission("note.modifier")]
    public async Task<IActionResult> Modifier(Guid id, ModifierNoteRequeteApi requete, CancellationToken ct)
    {
        var commande = new ModifierNoteCommand(_utilisateurCourant.EtablissementId!.Value, id, requete.NouvelleValeur,
            requete.Absent, requete.Motif, _utilisateurCourant.UtilisateurId!.Value);
        await _mediateur.Send(commande, ct);
        return NoContent();
    }
}

/// <summary>Corps de la requête pour créer une note.</summary>
/// <param name="EvaluationId">Identifiant de l'évaluation concernée.</param>
/// <param name="EleveId">Identifiant de l'élève concerné.</param>
/// <param name="Valeur">Valeur numérique de la note (optionnel si absent).</param>
/// <param name="Absent">Indique si l'élève était absent.</param>
public sealed record CreerNoteRequeteApi(Guid EvaluationId, Guid EleveId, decimal? Valeur, bool Absent);

/// <summary>Une note du lot à enregistrer (voir <see cref="NotesController.EnregistrerLot"/>).</summary>
public sealed record NoteLotItemApi(Guid EvaluationId, Guid EleveId, decimal? Valeur, bool Absent);

/// <summary>Corps de la requête pour enregistrer plusieurs notes en une seule opération.</summary>
/// <param name="Notes">La liste des notes à créer ou mettre à jour.</param>
public sealed record EnregistrerNotesLotRequeteApi(IReadOnlyList<NoteLotItemApi> Notes);

/// <summary>Corps de la requête pour modifier une note existante.</summary>
/// <param name="NouvelleValeur">Nouvelle valeur numérique de la note.</param>
/// <param name="Absent">Nouveau statut d'absence de l'élève.</param>
/// <param name="Motif">Motif facultatif de la modification.</param>
public sealed record ModifierNoteRequeteApi(decimal? NouvelleValeur, bool Absent, string? Motif);
