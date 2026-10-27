using System.Security.Cryptography;
using System.Text;
using GenieSoft.Application.Amorcage.Commands.AmorcerEtablissement;
using GenieSoft.Application.ReferentielPays.Queries.ObtenirReferentielPays;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace GenieSoft.Api.Controllers;

/// <summary>Options de configuration pour l'amorçage initial (clé secrète protégeant l'endpoint public de création d'établissement).</summary>
public sealed class AmorcageOptions
{
    /// <summary>Nom de la section de configuration correspondante ("Amorcage").</summary>
    public const string Section = "Amorcage";

    /// <summary>Clé secrète à fournir via l'en-tête X-Cle-Amorcage pour autoriser l'amorçage d'un établissement.</summary>
    public string CleSecrete { get; set; } = string.Empty;
}

/// <summary>Gère l'amorçage initial des établissements scolaires.</summary>
[ApiController]
[Route("api/amorcage")]
public sealed class AmorcageController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly AmorcageOptions _options;
    private readonly ILogger<AmorcageController> _logger;

    /// <summary>Initialise une nouvelle instance de <see cref="AmorcageController"/>.</summary>
    public AmorcageController(ISender mediateur, IOptions<AmorcageOptions> options, ILogger<AmorcageController> logger)
    {
        _mediateur = mediateur;
        _options = options.Value;
        _logger = logger;
    }

    /// <summary>Amorce un nouvel établissement scolaire avec une clé secrète. Retourne 401 si la clé d'amorçage est invalide ou manquante, 429 si la limite de débit est atteinte.</summary>
    /// <param name="cleAmorcage">Clé d'amorçage fournie via le header X-Cle-Amorcage.</param>
    /// <param name="commande">Les données de l'établissement à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>Le résultat de l'amorçage contenant les informations d'initialisation.</returns>
    [HttpPost("etablissement")]
    [AllowAnonymous]
    [EnableRateLimiting("amorcage")]
    public async Task<ActionResult<AmorcerEtablissementResult>> AmorcerEtablissement(
        [FromHeader(Name = "X-Cle-Amorcage")] string? cleAmorcage,
        AmorcerEtablissementCommand commande,
        CancellationToken ct)
    {
        if (string.IsNullOrEmpty(_options.CleSecrete) || cleAmorcage is null ||
            !CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(cleAmorcage),
                Encoding.UTF8.GetBytes(_options.CleSecrete)))
        {
            _logger.LogWarning(
                "Tentative d'amorçage avec clé invalide ou manquante depuis {AdresseIp}",
                HttpContext.Connection.RemoteIpAddress);
            return Unauthorized();
        }

        var resultat = await _mediateur.Send(commande, ct);

        // RAPPORT.md / spec dashboard-controle : cet endpoint est la SEULE écriture
        // autorisée depuis le dashboard de contrôle séparé — toute création doit être
        // visible immédiatement dans les journaux, puisqu'une activité inhabituelle ici
        // (clé compromise) doit être détectée vite, pas découverte après coup.
        _logger.LogWarning(
            "Nouvel établissement amorcé : {EtablissementId} ({NomEtablissement}), utilisateur admin {UtilisateurId}",
            resultat.EtablissementId, commande.NomEtablissement, resultat.UtilisateurId);

        return Ok(resultat);
    }

    /// <summary>Pays du référentiel, pour choisir celui de l'établissement à amorcer (RAPPORT.md §127.10). Même clé et même
    /// limite de débit que l'amorçage : 401 si la clé est invalide ou manquante, 429 si la limite est atteinte.</summary>
    /// <param name="cleAmorcage">Clé d'amorçage fournie via le header X-Cle-Amorcage.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    [HttpGet("pays")]
    [AllowAnonymous]
    [EnableRateLimiting("amorcage")]
    public async Task<ActionResult<IReadOnlyList<PaysDto>>> ObtenirPays(
        [FromHeader(Name = "X-Cle-Amorcage")] string? cleAmorcage,
        CancellationToken ct)
    {
        if (string.IsNullOrEmpty(_options.CleSecrete) || cleAmorcage is null ||
            !CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(cleAmorcage),
                Encoding.UTF8.GetBytes(_options.CleSecrete)))
        {
            _logger.LogWarning(
                "Lecture des pays d'amorçage avec clé invalide ou manquante depuis {AdresseIp}",
                HttpContext.Connection.RemoteIpAddress);
            return Unauthorized();
        }

        return Ok(await _mediateur.Send(new ObtenirReferentielPaysQuery(), ct));
    }
}
