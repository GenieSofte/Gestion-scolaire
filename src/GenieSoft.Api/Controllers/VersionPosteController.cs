using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Travail 14b : la dernière version du logiciel des postes, où la télécharger, son empreinte SHA-256 (le poste refuse un
/// fichier qui ne correspond pas) et la version minimale acceptée à la synchronisation. Lu dans la section « VersionPoste »
/// (écrite par construire-installeur.ps1 -Production). Public : rien de sensible, et le poste le lit avant toute connexion.</summary>
[ApiController]
[Route("api/version-poste")]
public sealed class VersionPosteController(IConfiguration configuration) : ControllerBase
{
    /// <summary>Dernière version du poste et version minimale exigée.</summary>
    [HttpGet]
    [AllowAnonymous]
    public ActionResult<VersionPosteDto> Obtenir()
    {
        var section = configuration.GetSection("VersionPoste");
        var derniere = section["Derniere"];
        if (string.IsNullOrWhiteSpace(derniere)) return NoContent(); // aucune version publiée : rien à proposer
        return Ok(new VersionPosteDto(derniere, section["Minimale"] ?? "", section["Adresse"] ?? "", section["Empreinte"] ?? "", section["Nouveautes"] ?? "", section["Signature"] ?? ""));
    }

    /// <summary>Vrai si <paramref name="versionPoste"/> est sous la minimale configurée. Sans minimale : jamais.
    /// Un poste qui n'envoie pas sa version date d'avant ce contrôle, donc d'avant toute minimale : il est trop ancien.</summary>
    public static bool EstTropAncien(string? minimale, string? versionPoste)
    {
        if (!Version.TryParse(minimale, out var min)) return false;
        return !Version.TryParse(versionPoste, out var poste) || poste < min;
    }
}

/// <summary>Annonce de version pour les postes.</summary>
/// <remarks>Signature : ECDSA de « GenieSoft-MAJ|version|empreinte » par la clé privée de GenieSoft (audit S2), vérifiée par le poste.</remarks>
public sealed record VersionPosteDto(string Derniere, string Minimale, string Adresse, string Empreinte, string Nouveautes, string Signature = "");
