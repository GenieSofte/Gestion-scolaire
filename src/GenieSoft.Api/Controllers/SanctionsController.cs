using GenieSoft.Api.Authorization;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.Sanctions.Commands.ChangerStatutSanction;
using GenieSoft.Application.Sanctions.Commands.CreerSanction;
using GenieSoft.Application.Sanctions.Queries.ObtenirSanctions;
using GenieSoft.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Gère les sanctions disciplinaires appliquées aux élèves.</summary>
[ApiController]
[Route("api/sanctions")]
public sealed class SanctionsController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    /// <summary>Initialise une nouvelle instance de <see cref="SanctionsController"/>.</summary>
    public SanctionsController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    /// <summary>Liste les sanctions de l'établissement courant. Requiert la permission de consultation.</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>La liste des sanctions correspondantes.</returns>
    [HttpGet]
    [RequierPermission("sanction.consulter")]
    public async Task<ActionResult<IReadOnlyList<SanctionDto>>> ObtenirListe(CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new ObtenirSanctionsQuery(_utilisateurCourant.EtablissementId!.Value), ct);
        return Ok(resultat);
    }

    /// <summary>Crée une nouvelle sanction discipline pour un élève suite à un incident. Retourne 404 si l'élève, l'incident ou le type de sanction n'existe pas dans l'établissement courant. Requiert la permission de création.</summary>
    /// <param name="requete">Les données de la sanction à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'identifiant de la sanction créée.</returns>
    [HttpPost]
    [RequierPermission("sanction.creer")]
    public async Task<ActionResult<Guid>> Creer(CreerSanctionRequeteApi requete, CancellationToken ct)
    {
        var commande = new CreerSanctionCommand(
            _utilisateurCourant.EtablissementId!.Value, requete.IncidentId, requete.EleveId, requete.TypeSanctionId,
            requete.DateDebut, requete.DateFin, _utilisateurCourant.UtilisateurId!.Value);
        var id = await _mediateur.Send(commande, ct);
        return CreatedAtAction(nameof(ObtenirListe), new { id }, id);
    }

    /// <summary>Modifie le statut d'une sanction (création, validation, annulation). Retourne 404 si la sanction n'existe pas dans l'établissement courant. Requiert la permission de changement de statut.</summary>
    /// <param name="id">Identifiant de la sanction dont modifier le statut.</param>
    /// <param name="requete">Le nouveau statut et motif d'annulation si pertinent.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    [HttpPost("{id:guid}/changer-statut")]
    [RequierPermission("sanction.changer_statut")]
    public async Task<IActionResult> ChangerStatut(Guid id, ChangerStatutSanctionRequeteApi requete, CancellationToken ct)
    {
        var validePar = requete.NouveauStatut == StatutSanction.Validee ? _utilisateurCourant.UtilisateurId!.Value : (Guid?)null;
        var commande = new ChangerStatutSanctionCommand(_utilisateurCourant.EtablissementId!.Value, id, requete.NouveauStatut, validePar, requete.MotifAnnulation);
        await _mediateur.Send(commande, ct);
        return NoContent();
    }
}

/// <summary>Corps de la requête pour créer une sanction.</summary>
/// <param name="IncidentId">Identifiant de l'incident à l'origine de la sanction.</param>
/// <param name="EleveId">Identifiant de l'élève sanctionné.</param>
/// <param name="TypeSanctionId">Identifiant du type de sanction appliquée.</param>
/// <param name="DateDebut">Date de début de la sanction (optionnel).</param>
/// <param name="DateFin">Date de fin de la sanction (optionnel).</param>
public sealed record CreerSanctionRequeteApi(Guid IncidentId, Guid EleveId, Guid TypeSanctionId, DateTime? DateDebut, DateTime? DateFin);

/// <summary>Corps de la requête pour modifier le statut d'une sanction.</summary>
/// <param name="NouveauStatut">Nouveau statut de la sanction.</param>
/// <param name="MotifAnnulation">Motif si la sanction est annulée (optionnel).</param>
public sealed record ChangerStatutSanctionRequeteApi(StatutSanction NouveauStatut, string? MotifAnnulation);
