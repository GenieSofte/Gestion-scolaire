using GenieSoft.Api.Authorization;
using GenieSoft.Application.AlertesAbsence.Commands.ChangerStatutAlerteAbsence;
using GenieSoft.Application.AlertesAbsence.Commands.CreerAlerteAbsence;
using GenieSoft.Application.AlertesAbsence.Queries.ObtenirAlertesAbsence;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Gère les alertes d'absence des élèves.</summary>
[ApiController]
[Route("api/alertes-absence")]
public sealed class AlertesAbsenceController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    /// <summary>Initialise une nouvelle instance de <see cref="AlertesAbsenceController"/>.</summary>
    public AlertesAbsenceController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    /// <summary>Liste les alertes d'absence de l'établissement courant.</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>La liste des alertes d'absence.</returns>
    [HttpGet]
    [RequierPermission("alerte_absence.consulter")]
    public async Task<ActionResult<IReadOnlyList<AlerteAbsenceDto>>> ObtenirListe(CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new ObtenirAlertesAbsenceQuery(_utilisateurCourant.EtablissementId!.Value), ct);
        return Ok(resultat);
    }

    /// <summary>Crée une nouvelle alerte d'absence pour un élève.</summary>
    /// <param name="requete">Les données de l'alerte à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'identifiant de l'alerte créée.</returns>
    [HttpPost]
    [RequierPermission("alerte_absence.creer")]
    public async Task<ActionResult<Guid>> Creer(CreerAlerteAbsenceRequeteApi requete, CancellationToken ct)
    {
        var commande = new CreerAlerteAbsenceCommand(_utilisateurCourant.EtablissementId!.Value, requete.EleveId, requete.TypeAlerte, requete.SeuilAtteint, requete.Message);
        var id = await _mediateur.Send(commande, ct);
        return CreatedAtAction(nameof(ObtenirListe), new { id }, id);
    }

    /// <summary>Change le statut d'une alerte d'absence. Retourne 404 si l'alerte n'existe pas dans l'établissement courant.</summary>
    /// <param name="id">Identifiant de l'alerte.</param>
    /// <param name="requete">Les données de mise à jour du statut.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>Pas de contenu.</returns>
    [HttpPost("{id:guid}/changer-statut")]
    [RequierPermission("alerte_absence.changer_statut")]
    public async Task<IActionResult> ChangerStatut(Guid id, ChangerStatutAlerteAbsenceRequeteApi requete, CancellationToken ct)
    {
        var commande = new ChangerStatutAlerteAbsenceCommand(_utilisateurCourant.EtablissementId!.Value, id, requete.NouveauStatut);
        await _mediateur.Send(commande, ct);
        return NoContent();
    }
}

/// <summary>Corps de la requête pour créer une alerte d'absence.</summary>
/// <param name="EleveId">Identifiant de l'élève.</param>
/// <param name="TypeAlerte">Type d'alerte d'absence à créer.</param>
/// <param name="SeuilAtteint">Seuil d'absence ayant déclenché l'alerte (optionnel).</param>
/// <param name="Message">Message personnalisé de l'alerte (optionnel).</param>
public sealed record CreerAlerteAbsenceRequeteApi(Guid EleveId, TypeAlerte TypeAlerte, int? SeuilAtteint, string? Message);

/// <summary>Corps de la requête pour changer le statut d'une alerte d'absence.</summary>
/// <param name="NouveauStatut">Le nouveau statut de l'alerte.</param>
public sealed record ChangerStatutAlerteAbsenceRequeteApi(StatutAlerte NouveauStatut);
