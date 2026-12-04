using GenieSoft.Api.Authorization;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.Synchronisation.Commands.PousserChangements;
using GenieSoft.Application.Synchronisation.Queries.TirerChangements;
using GenieSoft.Contracts.Synchronisation;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace GenieSoft.Api.Controllers;

/// <summary>Endpoints du protocole de synchronisation offline-first (portée
/// actuelle : entité Eleve seule, preuve du moteur — voir la feuille de
/// route de synchronisation).</summary>
[ApiController]
[Route("api/sync")]
[EnableRateLimiting("synchronisation")]
public sealed class SyncController : ControllerBase
{
    /// <summary>AUDIT Y9 : plafond d'un envoi. Le poste envoie par lots de 500 ; la marge couvre les postes pas encore mis à jour.</summary>
    public const int MaxChangementsParEnvoi = 5000;

    private readonly ISender _mediateur;

    /// <summary>Finances, Travail 6d : posé à 3 au moment de la bascule pour qu'aucun ancien poste ne continue à écrire ; 0 = pas de contrôle.</summary>
    private readonly int _versionMinimale;
    private readonly ICurrentUserService _utilisateurCourant;

    /// <summary>Travail 14b : version minimale du logiciel du poste (en-tête X-GenieSoft-Version) ; vide = pas de contrôle.</summary>
    private readonly string? _versionPosteMinimale;

    /// <summary>Initialise une nouvelle instance de <see cref="SyncController"/>.</summary>
    public SyncController(ISender mediateur, ICurrentUserService utilisateurCourant, IConfiguration configuration)
    {
        _versionMinimale = configuration.GetValue("Synchronisation:VersionProtocoleMinimale", 0);
        _versionPosteMinimale = configuration["VersionPoste:Minimale"];
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    /// <summary>Reçoit les changements en attente d'un appareil et les applique. Requiert la permission "synchronisation.pousser".</summary>
    [HttpPost("push")]
    [RequestSizeLimit(16 * 1024 * 1024)] // Travail 10e : photos et visuels voyagent ici ; le poste découpe ses envois à ~4 Mo.
    [RequierPermission("synchronisation.pousser")]
    public async Task<ActionResult<PousserChangementsReponseDto>> Pousser(PousserChangementsRequeteDto requete, CancellationToken ct)
    {
        if (requete.Changements is null || requete.Changements.Count > MaxChangementsParEnvoi)
            return BadRequest(new { erreur = $"Un envoi compte au plus {MaxChangementsParEnvoi} changements." });

        if (requete.VersionProtocole < _versionMinimale
            || VersionPosteController.EstTropAncien(_versionPosteMinimale, Request.Headers["X-GenieSoft-Version"].ToString()))
            return StatusCode(StatusCodes.Status426UpgradeRequired,
                new { erreur = "Ce poste doit être mis à jour avant de synchroniser. Ses saisies sont conservées." });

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
