using System.Security.Cryptography;
using System.Text;
using GenieSoft.Application.Amorcage.Commands.AmorcerEtablissement;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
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

    /// <summary>Initialise une nouvelle instance de <see cref="AmorcageController"/>.</summary>
    public AmorcageController(ISender mediateur, IOptions<AmorcageOptions> options)
    {
        _mediateur = mediateur;
        _options = options.Value;
    }

    /// <summary>Amorce un nouvel établissement scolaire avec une clé secrète. Retourne 401 si la clé d'amorçage est invalide ou manquante.</summary>
    /// <param name="cleAmorcage">Clé d'amorçage fournie via le header X-Cle-Amorcage.</param>
    /// <param name="commande">Les données de l'établissement à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>Le résultat de l'amorçage contenant les informations d'initialisation.</returns>
    [HttpPost("etablissement")]
    [AllowAnonymous]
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
            return Unauthorized();
        }

        var resultat = await _mediateur.Send(commande, ct);
        return Ok(resultat);
    }
}
