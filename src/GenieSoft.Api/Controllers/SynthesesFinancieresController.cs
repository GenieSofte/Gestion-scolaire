using GenieSoft.Api.Authorization;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.SynthesesFinancieres.Queries.ObtenirSynthesesFinancieres;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Fournit les synthèses financières des élèves (soldes, paiements dus, etc.).</summary>
[ApiController]
[Route("api/syntheses-financieres")]
public sealed class SynthesesFinancieresController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    /// <summary>Initialise une nouvelle instance de <see cref="SynthesesFinancieresController"/>.</summary>
    public SynthesesFinancieresController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    /// <summary>Obtient la synthèse financière de tous les élèves de l'établissement courant. Requiert la permission de consultation.</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>La liste des synthèses financières par élève.</returns>
    [HttpGet]
    [RequierPermission("synthese_financiere.consulter")]
    public async Task<ActionResult<IReadOnlyList<SyntheseFinanciereEleveDto>>> ObtenirListe(CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new ObtenirSynthesesFinancieresQuery(_utilisateurCourant.EtablissementId!.Value), ct);
        return Ok(resultat);
    }
}
