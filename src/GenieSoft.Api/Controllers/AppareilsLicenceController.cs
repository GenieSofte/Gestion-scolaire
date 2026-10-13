using System.Security.Cryptography;
using System.Text;
using GenieSoft.Application.Appareils.Commands.ChangerStatutLicenceAppareil;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace GenieSoft.Api.Controllers;

/// <summary>Options de configuration pour la validation/le refus d'un appareil depuis le
/// dashboard de contrôle (clé secrète dédiée, distincte de celle de l'amorçage — voir
/// docs/superpowers/specs/2026-10-12-licence-appareil-design.md, section "Décision
/// supplémentaire à valider").</summary>
public sealed class DashboardAppareilsOptions
{
    /// <summary>Nom de la section de configuration correspondante ("DashboardAppareils").</summary>
    public const string Section = "DashboardAppareils";

    /// <summary>Clé secrète à fournir via l'en-tête X-Cle-Dashboard-Appareils pour autoriser le changement de statut de licence d'un appareil.</summary>
    public string CleSecrete { get; set; } = string.Empty;
}

/// <summary>Valide ou refuse un appareil — SEULE écriture possible sur la licence d'un
/// appareil. Jamais accessible via le compte JWT de l'établissement (sinon un
/// établissement pourrait copier le logiciel puis s'auto-approuver, ce qui annule la
/// protection) : appelé exclusivement, serveur à serveur, par le backend du dashboard
/// de contrôle, jamais depuis un navigateur. Même patron que AmorcageController.</summary>
[ApiController]
[Route("api/appareils")]
public sealed class AppareilsLicenceController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly DashboardAppareilsOptions _options;
    private readonly ILogger<AppareilsLicenceController> _logger;

    /// <summary>Initialise une nouvelle instance de <see cref="AppareilsLicenceController"/>.</summary>
    public AppareilsLicenceController(ISender mediateur, IOptions<DashboardAppareilsOptions> options, ILogger<AppareilsLicenceController> logger)
    {
        _mediateur = mediateur;
        _options = options.Value;
        _logger = logger;
    }

    /// <summary>Valide ou refuse un appareil. Retourne 401 si la clé est invalide ou
    /// manquante, 429 si la limite de débit est atteinte.</summary>
    /// <param name="etablissementId">Établissement propriétaire de l'appareil.</param>
    /// <param name="id">Identifiant de l'appareil.</param>
    /// <param name="cleDashboard">Clé secrète fournie via l'en-tête X-Cle-Dashboard-Appareils.</param>
    /// <param name="requete">Autoriser (true) ou refuser (false) l'appareil.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    [HttpPut("{id:guid}/statut-licence/etablissement/{etablissementId:guid}")]
    [AllowAnonymous]
    [EnableRateLimiting("dashboard-appareils")]
    public async Task<ActionResult> ChangerStatutLicence(
        Guid etablissementId, Guid id,
        [FromHeader(Name = "X-Cle-Dashboard-Appareils")] string? cleDashboard,
        ChangerStatutLicenceRequeteApi requete,
        CancellationToken ct)
    {
        if (string.IsNullOrEmpty(_options.CleSecrete) || cleDashboard is null ||
            !CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(cleDashboard),
                Encoding.UTF8.GetBytes(_options.CleSecrete)))
        {
            _logger.LogWarning(
                "Tentative de changement de statut de licence avec clé invalide ou manquante depuis {AdresseIp}",
                HttpContext.Connection.RemoteIpAddress);
            return Unauthorized();
        }

        await _mediateur.Send(new ChangerStatutLicenceAppareilCommand(id, etablissementId, requete.Autoriser, requete.CiblerSecondaire), ct);

        _logger.LogWarning(
            "Statut de licence changé pour l'appareil {AppareilId} (établissement {EtablissementId}) : {Statut}",
            id, etablissementId, requete.Autoriser ? "Autorisé" : "Refusé");

        return NoContent();
    }
}

/// <summary>Corps de la requête pour valider/refuser un appareil.</summary>
/// <param name="Autoriser">true = autorise l'appareil, false = le refuse.</param>
/// <param name="CiblerSecondaire">true = cible l'emplacement d'empreinte secondaire de
/// l'appareil plutôt que son emplacement principal (voir Appareil.ValiderSecondaire/
/// RefuserSecondaire — correction du défaut C4 de la revue finale du 2026-10-13).</param>
public sealed record ChangerStatutLicenceRequeteApi(bool Autoriser, bool CiblerSecondaire = false);
