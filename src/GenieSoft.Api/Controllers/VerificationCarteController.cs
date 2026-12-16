using GenieSoft.Api.Services;
using GenieSoft.Application.CartesScolaires.Queries.VerifierCartePublique;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace GenieSoft.Api.Controllers;

/// <summary>La page ouverte par le QR d'une carte scolaire (RAPPORT.md §232) : n'importe quel téléphone la lit, sans application ni
/// compte. Adresse imprimée dans le QR : <c>HTTPS://VERIFICATION.GENIESOFTE.COM/C/{école}/{code}</c>.</summary>
[ApiController]
[Route("c")]
[ApiExplorerSettings(IgnoreApi = true)]
public sealed class VerificationCarteController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ILogger<VerificationCarteController> _journal;

    /// <summary>Initialise une nouvelle instance de <see cref="VerificationCarteController"/>.</summary>
    public VerificationCarteController(ISender mediateur, ILogger<VerificationCarteController> journal)
    {
        _mediateur = mediateur;
        _journal = journal;
    }

    /// <summary>La page de la carte : 200 (valide, annulée ou expirée), 404 (introuvable), 503 (panne), 429 (limite de débit).</summary>
    /// <param name="ecole">Le code de l'école (4 caractères).</param>
    /// <param name="code">Le code de la carte (casse et tiret ignorés).</param>
    /// <param name="ct">Jeton d'annulation.</param>
    [HttpGet("{ecole}/{code}")]
    [AllowAnonymous]
    [EnableRateLimiting("verification-carte")]
    public async Task<ContentResult> Verifier(string ecole, string code, CancellationToken ct)
    {
        // Jamais gardée en cache (le verdict vaut à l'heure affichée), jamais indexée, et rien d'autre que la page elle-même.
        Response.Headers.CacheControl = "no-store";
        Response.Headers["X-Robots-Tag"] = "noindex, nofollow";
        Response.Headers.ContentSecurityPolicy = PageVerificationCarte.PolitiqueContenu;
        try
        {
            var carte = await _mediateur.Send(new VerifierCartePubliqueQuery(ecole, code), ct);
            return Page(PageVerificationCarte.Html(carte), carte.Etat == EtatCartePublique.Introuvable ? 404 : 200);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _journal.LogError(ex, "Vérification publique d'une carte impossible");
            return Page(PageVerificationCarte.Indisponible(), 503);
        }
    }

    private static ContentResult Page(string html, int statut) =>
        new() { Content = html, ContentType = "text/html; charset=utf-8", StatusCode = statut };
}
