using System.Security.Cryptography;
using System.Text;
using GenieSoft.Application.ReferentielPays.Commands.CreerPays;
using GenieSoft.Application.ReferentielPays.Commands.ModifierPays;
using GenieSoft.Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace GenieSoft.Api.Controllers;

/// <summary>Référentiel des pays (RAPPORT.md §127.10) : ajouter ou corriger un pays est une affaire de données, pas de code.
/// Écriture réservée au dashboard de contrôle, serveur à serveur, avec la même clé que la suspension des établissements —
/// jamais par le compte JWT d'un établissement, qui pourrait sinon réécrire l'en-tête officiel de toutes les écoles du pays.
/// Le dashboard lit le référentiel directement (rôle « dashboard_lecture »).</summary>
[ApiController]
[Route("api/referentiel-pays")]
public sealed class ReferentielPaysController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly DashboardEtablissementsOptions _options;
    private readonly ILogger<ReferentielPaysController> _logger;

    public ReferentielPaysController(ISender mediateur, IOptions<DashboardEtablissementsOptions> options, ILogger<ReferentielPaysController> logger)
    {
        _mediateur = mediateur;
        _options = options.Value;
        _logger = logger;
    }

    /// <summary>Ajoute un pays. 400 si la fiche est invalide (un message par champ), 401 si la clé est invalide ou manquante,
    /// 409 si le code existe déjà, 429 si la limite de débit est atteinte.</summary>
    [HttpPost]
    [AllowAnonymous]
    [EnableRateLimiting("dashboard-etablissements")]
    public async Task<ActionResult<CreerPaysReponseApi>> Creer(
        [FromHeader(Name = "X-Cle-Dashboard-Etablissements")] string? cleDashboard,
        CreerPaysCommand commande,
        CancellationToken ct)
    {
        if (!CleValide(cleDashboard))
            return Unauthorized();

        var id = await _mediateur.Send(commande, ct);
        _logger.LogWarning("Pays ajouté au référentiel : {Code} ({Nom})", commande.Code, commande.Fiche?.Nom);
        return Ok(new CreerPaysReponseApi(id));
    }

    /// <summary>Remplace la fiche du pays et la reporte sur ses établissements, sans toucher aux mentions officielles qu'ils ont
    /// choisies. 404 si le code est inconnu ; mêmes autres réponses que <see cref="Creer"/>.</summary>
    [HttpPut("{code}")]
    [AllowAnonymous]
    [EnableRateLimiting("dashboard-etablissements")]
    public async Task<ActionResult<ModifierPaysReponseApi>> Modifier(
        string code,
        [FromHeader(Name = "X-Cle-Dashboard-Etablissements")] string? cleDashboard,
        FichePays fiche,
        CancellationToken ct)
    {
        if (!CleValide(cleDashboard))
            return Unauthorized();

        var nombre = await _mediateur.Send(new ModifierPaysCommand(code, fiche), ct);
        _logger.LogWarning("Fiche du pays {Code} modifiée, reportée sur {Nombre} établissement(s)", code, nombre);
        return Ok(new ModifierPaysReponseApi(nombre));
    }

    private bool CleValide(string? cleDashboard)
    {
        if (!string.IsNullOrEmpty(_options.CleSecrete) && cleDashboard is not null &&
            CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(cleDashboard), Encoding.UTF8.GetBytes(_options.CleSecrete)))
            return true;

        _logger.LogWarning(
            "Tentative d'écriture du référentiel des pays avec clé invalide ou manquante depuis {AdresseIp}",
            HttpContext.Connection.RemoteIpAddress);
        return false;
    }
}

/// <summary>Réponse à l'ajout d'un pays.</summary>
public sealed record CreerPaysReponseApi(Guid Id);

/// <summary>Réponse à la modification d'un pays : nombre d'établissements dont la copie a été mise à jour.</summary>
public sealed record ModifierPaysReponseApi(int EtablissementsMisAJour);
