using GenieSoft.Api.Authorization;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.IncidentsDisciplinaires.Commands.ChangerStatutIncidentDisciplinaire;
using GenieSoft.Application.IncidentsDisciplinaires.Commands.CreerIncidentDisciplinaire;
using GenieSoft.Application.IncidentsDisciplinaires.Queries.ObtenirIncidentsDisciplinaires;
using GenieSoft.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Gère les incidents disciplinaires survenus dans l'établissement.</summary>
[ApiController]
[Route("api/incidents-disciplinaires")]
public sealed class IncidentsDisciplinairesController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    /// <summary>Initialise une nouvelle instance de <see cref="IncidentsDisciplinairesController"/>.</summary>
    public IncidentsDisciplinairesController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    /// <summary>Liste les incidents disciplinaires de l'établissement courant. Requiert la permission "incident_disciplinaire.consulter".</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>La liste des incidents disciplinaires correspondants.</returns>
    [HttpGet]
    [RequierPermission("incident_disciplinaire.consulter")]
    public async Task<ActionResult<IReadOnlyList<IncidentDisciplinaireDto>>> ObtenirListe(CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new ObtenirIncidentsDisciplinairesQuery(_utilisateurCourant.EtablissementId!.Value), ct);
        return Ok(resultat);
    }

    /// <summary>Enregistre un nouvel incident disciplinaire pour un élève. Requiert la permission "incident_disciplinaire.creer".</summary>
    /// <param name="requete">Les données d'incident à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'identifiant de l'incident disciplinaire créé.</returns>
    [HttpPost]
    [RequierPermission("incident_disciplinaire.creer")]
    public async Task<ActionResult<Guid>> Creer(CreerIncidentDisciplinaireRequeteApi requete, CancellationToken ct)
    {
        var commande = new CreerIncidentDisciplinaireCommand(
            _utilisateurCourant.EtablissementId!.Value, requete.EleveId, requete.TypeIncidentId, requete.Date,
            requete.ClasseId, requete.Lieu, requete.Gravite, requete.Description);
        var id = await _mediateur.Send(commande, ct);
        return CreatedAtAction(nameof(ObtenirListe), new { id }, id);
    }

    /// <summary>Change le statut d'un incident disciplinaire. Requiert la permission "incident_disciplinaire.changer_statut". Retourne 404 si l'incident n'appartient pas à l'établissement courant.</summary>
    /// <param name="id">Identifiant de l'incident à modifier.</param>
    /// <param name="requete">Les nouvelles données d'état.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>Pas de contenu.</returns>
    [HttpPost("{id:guid}/changer-statut")]
    [RequierPermission("incident_disciplinaire.changer_statut")]
    public async Task<IActionResult> ChangerStatut(Guid id, ChangerStatutIncidentDisciplinaireRequeteApi requete, CancellationToken ct)
    {
        var commande = new ChangerStatutIncidentDisciplinaireCommand(_utilisateurCourant.EtablissementId!.Value, id, requete.NouveauStatut);
        await _mediateur.Send(commande, ct);
        return NoContent();
    }
}

/// <summary>Corps de la requête pour créer un nouvel incident disciplinaire.</summary>
/// <param name="EleveId">Identifiant de l'élève impliqué dans l'incident.</param>
/// <param name="TypeIncidentId">Identifiant du type d'incident disciplinaire.</param>
/// <param name="Date">Date et heure de l'incident.</param>
/// <param name="ClasseId">Identifiant de la classe où l'incident s'est produit (optionnel).</param>
/// <param name="Lieu">Lieu précis de l'incident dans l'établissement (optionnel).</param>
/// <param name="Gravite">Niveau de gravité de l'incident (optionnel).</param>
/// <param name="Description">Description détaillée de l'incident (optionnelle).</param>
public sealed record CreerIncidentDisciplinaireRequeteApi(
    Guid EleveId, Guid TypeIncidentId, DateTime Date, Guid? ClasseId, string? Lieu, GraviteIncident? Gravite, string? Description);

/// <summary>Corps de la requête pour changer le statut d'un incident disciplinaire.</summary>
/// <param name="NouveauStatut">Le nouveau statut de l'incident.</param>
public sealed record ChangerStatutIncidentDisciplinaireRequeteApi(StatutIncident NouveauStatut);
