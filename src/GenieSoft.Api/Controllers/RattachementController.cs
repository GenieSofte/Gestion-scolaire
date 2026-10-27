using GenieSoft.Application.Rattachement.Queries.TrouverEtablissementParCode;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace GenieSoft.Api.Controllers;

/// <summary>Rattachement d'un poste neuf à son école (2026-10-28) : le poste n'a encore ni établissement ni compte, d'où une porte anonyme.</summary>
[ApiController]
[Route("api/rattachement")]
public sealed class RattachementController : ControllerBase
{
    private readonly ISender _mediateur;

    /// <summary>Initialise une nouvelle instance de <see cref="RattachementController"/>.</summary>
    public RattachementController(ISender mediateur) => _mediateur = mediateur;

    /// <summary>L'école dont c'est le code de rattachement : 404 si le code n'existe pas, 429 si la limite de débit est atteinte.</summary>
    /// <param name="code">Le code affiché sur la fiche de l'école dans le tableau de bord (casse, espaces et tiret ignorés).</param>
    /// <param name="ct">Jeton d'annulation.</param>
    [HttpGet("{code}")]
    [AllowAnonymous]
    [EnableRateLimiting("rattachement")]
    public async Task<ActionResult<EtablissementRattachementDto>> Trouver(string code, CancellationToken ct)
    {
        var etablissement = await _mediateur.Send(new TrouverEtablissementParCodeQuery(code), ct);
        return etablissement is null ? NotFound(new { erreur = "Aucune école ne correspond à ce code." }) : Ok(etablissement);
    }
}
