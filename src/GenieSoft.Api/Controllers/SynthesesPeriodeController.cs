using GenieSoft.Api.Authorization;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.SynthesesPeriodeEleve.Commands.GenererSynthesesPeriode;
using GenieSoft.Application.SynthesesPeriodeEleve.Queries.ObtenirSynthesesPeriode;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Gère les synthèses périodiques des élèves pour chaque classe et période.</summary>
[ApiController]
[Route("api/syntheses-periode")]
public sealed class SynthesesPeriodeController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    /// <summary>Initialise une nouvelle instance de <see cref="SynthesesPeriodeController"/>.</summary>
    public SynthesesPeriodeController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    /// <summary>Récupère les synthèses périodiques d'une classe pour une période donnée. Nécessite la permission 'synthese_periode.consulter'.</summary>
    /// <param name="classeId">Identifiant de la classe.</param>
    /// <param name="periodeId">Identifiant de la période.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>La liste des synthèses périodiques des élèves.</returns>
    [HttpGet]
    [RequierPermission("synthese_periode.consulter")]
    public async Task<ActionResult<IReadOnlyList<SynthesePeriodeEleveDto>>> ObtenirListe(
        [FromQuery] Guid classeId, [FromQuery] Guid periodeId, CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new ObtenirSynthesesPeriodeQuery(_utilisateurCourant.EtablissementId!.Value, classeId, periodeId), ct);
        return Ok(resultat);
    }

    /// <summary>Génère les synthèses périodiques pour tous les élèves d'une classe et d'une période. Nécessite la permission 'synthese_periode.generer'.</summary>
    /// <param name="requete">Les données de la génération (classe et période).</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>Pas de contenu (204) en cas de succès.</returns>
    [HttpPost("generer")]
    [RequierPermission("synthese_periode.generer")]
    public async Task<IActionResult> Generer(GenererSynthesesPeriodeRequeteApi requete, CancellationToken ct)
    {
        var commande = new GenererSynthesesPeriodeCommand(_utilisateurCourant.EtablissementId!.Value, requete.ClasseId, requete.PeriodeId);
        await _mediateur.Send(commande, ct);
        return NoContent();
    }
}

/// <summary>Corps de la requête pour générer les synthèses périodiques.</summary>
/// <param name="ClasseId">Identifiant de la classe.</param>
/// <param name="PeriodeId">Identifiant de la période.</param>
public sealed record GenererSynthesesPeriodeRequeteApi(Guid ClasseId, Guid PeriodeId);
