using GenieSoft.Api.Authorization;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.Matricules.Commands.AttribuerPlageMatricule;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Numérotation automatique des matricules (RAPPORT.md §139) : le serveur réserve à chaque poste des plages de numéros, que le poste
/// consomme hors ligne.</summary>
[ApiController]
[Route("api/matricules")]
public sealed class MatriculesController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    /// <summary>Initialise une nouvelle instance de <see cref="MatriculesController"/>.</summary>
    public MatriculesController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    /// <summary>Réserve la plage suivante pour le poste. Même permission que la synchronisation : tout poste qui synchronise peut inscrire.</summary>
    [HttpPost("plages")]
    [RequierPermission("synchronisation.pousser")]
    public async Task<ActionResult<PlageMatriculeDto>> AttribuerPlage(AttribuerPlageMatriculeRequeteApi requete, CancellationToken ct) =>
        Ok(await _mediateur.Send(new AttribuerPlageMatriculeCommand(
            _utilisateurCourant.EtablissementId!.Value, requete.AppareilId, requete.Cle, requete.DemandeId), ct));
}

/// <summary>Corps de la demande d'une plage de matricules.</summary>
public sealed record AttribuerPlageMatriculeRequeteApi(Guid AppareilId, string Cle, Guid DemandeId);
