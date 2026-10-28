using GenieSoft.Api.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Vérification du réglage "Relais:Nombre" sur l'hébergeur réel (audit de sécurité du 2026-10-28, étape 4). Réservé à
/// l'administrateur de l'école : la réponse montre des adresses internes à l'hébergeur.</summary>
[ApiController]
[Route("api/diagnostic")]
public sealed class DiagnosticController : ControllerBase
{
    private readonly IConfiguration _configuration;

    /// <summary>Initialise une nouvelle instance de <see cref="DiagnosticController"/>.</summary>
    public DiagnosticController(IConfiguration configuration) => _configuration = configuration;

    /// <summary>Ce que le serveur sait de l'adresse de l'appelant. <see cref="AdresseVueDto.Adresse"/> est celle sur laquelle porte la
    /// limite de débit ; les autres champs permettent de choisir le bon réglage quand elle n'est pas l'adresse publique de l'appelant.</summary>
    [HttpGet("adresse")]
    [RequierPermission("etablissement.modifier")]
    public ActionResult<AdresseVueDto> AdresseVue() => Ok(new AdresseVueDto(
        HttpContext.Connection.RemoteIpAddress?.ToString(),
        _configuration.GetValue("Relais:Nombre", 0),
        // Entrées de X-Forwarded-For que le serveur n'a pas retenues (toutes, si aucun relais n'est déclaré), de gauche à droite.
        Request.Headers["X-Forwarded-For"].ToString(),
        // Adresse de la connexion avant lecture de l'en-tête : celle du dernier relais. Vide si l'en-tête n'a pas été lu.
        Request.Headers["X-Original-For"].ToString(),
        HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>().EnvironmentName));
}

/// <summary>Adresse retenue pour l'appelant (<c>null</c> si aucune), réglage lu, en-têtes restants et environnement du serveur.</summary>
public sealed record AdresseVueDto(string? Adresse, int NombreRelais, string EnTeteRestant, string AdresseDuRelais, string Environnement);
