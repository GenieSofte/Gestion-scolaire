using GenieSoft.Api.Authorization;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.Synchronisation.Commands.PousserChangements;
using GenieSoft.Application.Synchronisation.Queries.TirerChangements;
using GenieSoft.Contracts.Synchronisation;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Endpoints du protocole de synchronisation offline-first (portée
/// actuelle : entité Eleve seule, preuve du moteur — voir la feuille de
/// route de synchronisation).</summary>
[ApiController]
[Route("api/sync")]
public sealed class SyncController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    /// <summary>Initialise une nouvelle instance de <see cref="SyncController"/>.</summary>
    public SyncController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    /// <summary>Reçoit les changements en attente d'un appareil et les applique. Requiert la permission "synchronisation.pousser".</summary>
    [HttpPost("push")]
    [RequierPermission("synchronisation.pousser")]
    public async Task<ActionResult<PousserChangementsReponseDto>> Pousser(PousserChangementsRequeteDto requete, CancellationToken ct)
    {
        var commande = new PousserChangementsCommand(
            _utilisateurCourant.EtablissementId!.Value, requete.AppareilId, requete.Changements, requete.VersionProtocole,
            _utilisateurCourant.UtilisateurId, _utilisateurCourant.Permissions);
        var resultats = await _mediateur.Send(commande, ct);
        return Ok(new PousserChangementsReponseDto(resultats));
    }

    /// <summary>Renvoie les changements survenus depuis le curseur donné. Requiert la permission "synchronisation.tirer".</summary>
    [HttpGet("pull")]
    [RequierPermission("synchronisation.tirer")]
    public async Task<ActionResult<TirerChangementsReponseDto>> Tirer([FromQuery] long curseur, CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new TirerChangementsQuery(
            _utilisateurCourant.EtablissementId!.Value, curseur, _utilisateurCourant.Permissions, _utilisateurCourant.UtilisateurId), ct);
        return Ok(resultat);
    }
}
