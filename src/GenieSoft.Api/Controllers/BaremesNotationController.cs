using GenieSoft.Api.Authorization;
using GenieSoft.Application.BaremesNotation.Commands.CreerBaremeNotation;
using GenieSoft.Application.BaremesNotation.Queries.ObtenirBaremesNotation;
using GenieSoft.Application.Common.Interfaces;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Gère les barèmes de notation pour l'évaluation des élèves.</summary>
[ApiController]
[Route("api/baremes-notation")]
public sealed class BaremesNotationController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    /// <summary>Initialise une nouvelle instance de <see cref="BaremesNotationController"/>.</summary>
    public BaremesNotationController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    /// <summary>Liste les barèmes de notation de l'établissement courant.</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>La liste des barèmes de notation.</returns>
    [HttpGet]
    [RequierPermission("bareme_notation.consulter")]
    public async Task<ActionResult<IReadOnlyList<BaremeNotationDto>>> ObtenirListe(CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new ObtenirBaremesNotationQuery(_utilisateurCourant.EtablissementId), ct);
        return Ok(resultat);
    }

    /// <summary>Crée un nouveau barème de notation pour l'établissement courant.</summary>
    /// <param name="requete">Les données du barème à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'identifiant du barème créé.</returns>
    [HttpPost]
    [RequierPermission("bareme_notation.creer")]
    public async Task<ActionResult<Guid>> Creer(CreerBaremeNotationRequeteApi requete, CancellationToken ct)
    {
        var commande = new CreerBaremeNotationCommand(requete.NoteMaximale, Systeme: false, _utilisateurCourant.EtablissementId, requete.RegleArrondi);
        var id = await _mediateur.Send(commande, ct);
        return CreatedAtAction(nameof(ObtenirListe), new { id }, id);
    }
}

/// <summary>Corps de la requête pour créer un barème de notation.</summary>
/// <param name="NoteMaximale">Note maximale du barème (ex. 20 ou 100).</param>
/// <param name="RegleArrondi">Règle d'arrondi à appliquer aux notes (optionnelle).</param>
public sealed record CreerBaremeNotationRequeteApi(decimal NoteMaximale, string? RegleArrondi);
