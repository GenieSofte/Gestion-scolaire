using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Vérification du réglage "Relais:Nombre" sur l'hébergeur réel (audit de sécurité du 2026-10-28, étape 4) : renvoie l'adresse
/// que le serveur retient pour l'appelant, celle sur laquelle porte la limite de débit. Rien de plus que ce que l'appelant sait déjà ;
/// réservé aux comptes connectés pour ne pas ouvrir de porte anonyme.</summary>
[ApiController]
[Route("api/diagnostic")]
public sealed class DiagnosticController : ControllerBase
{
    /// <summary>Adresse de l'appelant telle que le serveur la voit, après lecture de X-Forwarded-For.</summary>
    [HttpGet("adresse")]
    [Authorize]
    public ActionResult<AdresseVueDto> AdresseVue() => Ok(new AdresseVueDto(HttpContext.Connection.RemoteIpAddress?.ToString()));
}

/// <summary>Adresse retenue pour l'appelant ; <c>null</c> si le serveur n'en connaît aucune.</summary>
public sealed record AdresseVueDto(string? Adresse);
