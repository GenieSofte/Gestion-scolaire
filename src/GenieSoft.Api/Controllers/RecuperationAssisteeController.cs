using System.Security.Cryptography;
using System.Text;
using GenieSoft.Application.Utilisateurs.Commands.ReinitialiserMotDePasseParSupport;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace GenieSoft.Api.Controllers;

/// <summary>Récupération assistée d'un administrateur (mot de passe oublié, lot 4) — appelée exclusivement, serveur à serveur, par le dashboard
/// GénieSoft (protégé par la double authentification), jamais par un établissement ni un navigateur. Même clé que la suspension
/// (<see cref="DashboardEtablissementsOptions"/>) : même frontière de confiance, le backend du dashboard.</summary>
[ApiController]
[Route("api/etablissements")]
public sealed class RecuperationAssisteeController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly DashboardEtablissementsOptions _options;
    private readonly ILogger<RecuperationAssisteeController> _logger;

    public RecuperationAssisteeController(ISender mediateur, IOptions<DashboardEtablissementsOptions> options, ILogger<RecuperationAssisteeController> logger)
    {
        _mediateur = mediateur;
        _options = options.Value;
        _logger = logger;
    }

    /// <summary>Réinitialise le mot de passe d'un administrateur de l'établissement (mot de passe temporaire de 24 h, à dicter au titulaire).
    /// 401 si la clé est invalide ou absente ; 400 si le compte n'est pas administrateur ou si le motif manque ; 404 si le compte est inconnu.</summary>
    [HttpPost("{etablissementId:guid}/administrateurs/{utilisateurId:guid}/reinitialisation-mot-de-passe")]
    [AllowAnonymous]
    [EnableRateLimiting("dashboard-etablissements")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<ActionResult<ReinitialiserMotDePasseParSupportResult>> Reinitialiser(
        Guid etablissementId,
        Guid utilisateurId,
        [FromHeader(Name = "X-Cle-Dashboard-Etablissements")] string? cleDashboard,
        RecuperationAssisteeRequeteApi requete,
        CancellationToken ct)
    {
        if (string.IsNullOrEmpty(_options.CleSecrete) || cleDashboard is null ||
            !CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(cleDashboard), Encoding.UTF8.GetBytes(_options.CleSecrete)))
        {
            _logger.LogWarning("Récupération assistée refusée : clé invalide ou manquante depuis {AdresseIp}", HttpContext.Connection.RemoteIpAddress);
            return Unauthorized();
        }

        var resultat = await _mediateur.Send(new ReinitialiserMotDePasseParSupportCommand(etablissementId, utilisateurId, requete.Motif, requete.Operateur), ct);

        _logger.LogWarning(
            "Récupération assistée : mot de passe de l'administrateur {UtilisateurId} (établissement {EtablissementId}) réinitialisé par {Operateur}. Motif : {Motif}",
            utilisateurId, etablissementId, requete.Operateur, requete.Motif);
        return Ok(resultat);
    }
}

/// <param name="Motif">Pourquoi, et comment l'identité a été vérifiée.</param>
/// <param name="Operateur">Compte du dashboard qui agit.</param>
public sealed record RecuperationAssisteeRequeteApi(string Motif, string Operateur);
