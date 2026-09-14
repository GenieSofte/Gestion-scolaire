using GenieSoft.Api.Authorization;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.TypesIncident.Commands.CreerTypeIncident;
using GenieSoft.Application.TypesIncident.Queries.ObtenirTypesIncident;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Gère les types d'incidents (retard, absence, insubordination, etc.) enregistrables dans la vie scolaire.</summary>
[ApiController]
[Route("api/types-incident")]
public sealed class TypesIncidentController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    /// <summary>Initialise une nouvelle instance de <see cref="TypesIncidentController"/>.</summary>
    public TypesIncidentController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    /// <summary>Liste tous les types d'incidents de l'établissement courant. Nécessite la permission 'type_incident.consulter'.</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>La liste des types d'incidents.</returns>
    [HttpGet]
    [RequierPermission("type_incident.consulter")]
    public async Task<ActionResult<IReadOnlyList<TypeIncidentDto>>> ObtenirListe(CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new ObtenirTypesIncidentQuery(_utilisateurCourant.EtablissementId), ct);
        return Ok(resultat);
    }

    /// <summary>Crée un nouveau type d'incident. Nécessite la permission 'type_incident.creer'.</summary>
    /// <param name="requete">Les données du type d'incident à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'identifiant du type d'incident créé.</returns>
    [HttpPost]
    [RequierPermission("type_incident.creer")]
    public async Task<ActionResult<Guid>> Creer(CreerTypeIncidentRequeteApi requete, CancellationToken ct)
    {
        var commande = new CreerTypeIncidentCommand(requete.Code, requete.Libelle, Systeme: false, _utilisateurCourant.EtablissementId!.Value);
        var id = await _mediateur.Send(commande, ct);
        return CreatedAtAction(nameof(ObtenirListe), new { id }, id);
    }
}

/// <summary>Corps de la requête pour créer un type d'incident.</summary>
/// <param name="Code">Code unique du type d'incident (ex. "RET", "ABS", "INSUB").</param>
/// <param name="Libelle">Libellé descriptif du type d'incident (ex. "Retard", "Absence", "Insubordination").</param>
public sealed record CreerTypeIncidentRequeteApi(string Code, string Libelle);
