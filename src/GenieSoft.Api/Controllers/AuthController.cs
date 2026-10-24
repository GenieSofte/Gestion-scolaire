using GenieSoft.Application.Utilisateurs.Commands.AuthentifierUtilisateur;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace GenieSoft.Api.Controllers;

/// <summary>Gère l'authentification des utilisateurs.</summary>
[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly ISender _mediateur;

    /// <summary>Initialise une nouvelle instance de <see cref="AuthController"/>.</summary>
    public AuthController(ISender mediateur) => _mediateur = mediateur;

    /// <summary>Authentifie un utilisateur et retourne un jeton d'accès.</summary>
    /// <param name="commande">Les identifiants d'authentification.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>Le jeton et les données de l'utilisateur authentifié.</returns>
    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("connexion")]
    public async Task<ActionResult<AuthentifierUtilisateurResult>> SeConnecter(AuthentifierUtilisateurCommand commande, CancellationToken ct)
    {
        var resultat = await _mediateur.Send(commande, ct);
        return Ok(resultat);
    }
}
