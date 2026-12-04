using System.Security.Cryptography;
using System.Text;
using GenieSoft.Application.Etablissements.Commands.ReactiverEtablissement;
using GenieSoft.Application.Etablissements.Commands.SuspendreEtablissement;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace GenieSoft.Api.Controllers;

/// <summary>Options de configuration pour la suspension/réactivation d'un établissement
/// depuis le dashboard de contrôle (clé secrète dédiée, distincte de celle des appareils —
/// voir docs/superpowers/specs/2026-10-13-suspension-etablissement-design.md).</summary>
public sealed class DashboardEtablissementsOptions
{
    /// <summary>Section de configuration lue au démarrage.</summary>
    public const string Section = "DashboardEtablissements";

    /// <summary>Clé commune, repli de transition quand la clé de la capacité n'est pas posée.</summary>
    public string CleSecrete { get; set; } = string.Empty;

    /// <summary>Une clé par capacité (audit Z6) : la fuite de l'une n'ouvre pas les autres.</summary>
    public string CleSuspension { get; set; } = string.Empty;
    /// <summary>Clé dédiée au référentiel des pays.</summary>
    public string CleReferentielPays { get; set; } = string.Empty;
    /// <summary>Clé dédiée à la récupération assistée.</summary>
    public string CleRecuperation { get; set; } = string.Empty;

    /// <summary>Clé à utiliser pour une capacité : la dédiée si posée, sinon la commune.</summary>
    public string CleEffective(CapaciteDashboard capacite)
    {
        var dediee = capacite switch
        {
            CapaciteDashboard.Suspension => CleSuspension,
            CapaciteDashboard.ReferentielPays => CleReferentielPays,
            _ => CleRecuperation,
        };
        return string.IsNullOrEmpty(dediee) ? CleSecrete : dediee;
    }

    /// <summary>Vrai si la clé fournie correspond, comparée en temps constant.</summary>
    public bool CleValide(CapaciteDashboard capacite, string? fournie)
    {
        var attendue = CleEffective(capacite);
        return !string.IsNullOrEmpty(attendue) && fournie is not null &&
            CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(fournie), Encoding.UTF8.GetBytes(attendue));
    }
}

/// <summary>Capacité du dashboard de contrôle, chacune avec sa propre clé.</summary>
public enum CapaciteDashboard
{
    /// <summary>Suspendre ou réactiver un établissement.</summary>
    Suspension,
    /// <summary>Gérer le référentiel des pays.</summary>
    ReferentielPays,
    /// <summary>Récupération assistée d'un compte.</summary>
    Recuperation,
}

/// <summary>Suspend ou réactive un établissement — SEULE écriture possible sur ce statut.
/// Jamais accessible via le compte JWT de l'établissement (sinon un établissement
/// suspendu pourrait s'auto-réactiver) : appelé exclusivement, serveur à serveur, par le
/// backend du dashboard de contrôle, jamais depuis un navigateur. Même patron que
/// AppareilsLicenceController.</summary>
[ApiController]
[Route("api/etablissements")]
public sealed class EtablissementsSuspensionController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly DashboardEtablissementsOptions _options;
    private readonly ILogger<EtablissementsSuspensionController> _logger;

    /// <summary>Construit le contrôleur avec ses dépendances injectées.</summary>
    public EtablissementsSuspensionController(ISender mediateur, IOptions<DashboardEtablissementsOptions> options, ILogger<EtablissementsSuspensionController> logger)
    {
        _mediateur = mediateur;
        _options = options.Value;
        _logger = logger;
    }

    /// <summary>Suspend ou réactive un établissement. Retourne 401 si la clé est invalide
    /// ou manquante, 429 si la limite de débit est atteinte.</summary>
    [HttpPut("{id:guid}/suspension")]
    [AllowAnonymous]
    [EnableRateLimiting("dashboard-etablissements")]
    public async Task<ActionResult> ChangerSuspension(
        Guid id,
        [FromHeader(Name = "X-Cle-Dashboard-Etablissements")] string? cleDashboard,
        ChangerSuspensionRequeteApi requete,
        CancellationToken ct)
    {
        if (!_options.CleValide(CapaciteDashboard.Suspension, cleDashboard))
        {
            _logger.LogWarning(
                "Tentative de changement de suspension avec clé invalide ou manquante depuis {AdresseIp}",
                HttpContext.Connection.RemoteIpAddress);
            return Unauthorized();
        }

        if (requete.Suspendu)
        {
            if (string.IsNullOrWhiteSpace(requete.Motif))
                return BadRequest(new { erreur = "Le motif de suspension est obligatoire." });

            await _mediateur.Send(new SuspendreEtablissementCommand(id, requete.Motif), ct);
        }
        else
        {
            await _mediateur.Send(new ReactiverEtablissementCommand(id), ct);
        }

        _logger.LogWarning(
            "Suspension changée pour l'établissement {EtablissementId} : {Statut}",
            id, requete.Suspendu ? $"Suspendu ({requete.Motif})" : "Réactivé");

        return NoContent();
    }
}

/// <summary>Corps de la requête pour suspendre/réactiver un établissement.</summary>
/// <param name="Suspendu">true = suspend l'établissement (Motif obligatoire), false = le réactive.</param>
/// <param name="Motif">Motif de la suspension — obligatoire si Suspendu est true, ignoré sinon.</param>
public sealed record ChangerSuspensionRequeteApi(bool Suspendu, string? Motif = null);
