using GenieSoft.Api.Authorization;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.Matieres.Commands.CreerMatiere;
using GenieSoft.Application.Matieres.Queries.ObtenirMatieres;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Gère les matières (disciplines) enseignées dans l'établissement.</summary>
[ApiController]
[Route("api/matieres")]
public sealed class MatieresController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    /// <summary>Initialise une nouvelle instance de <see cref="MatieresController"/>.</summary>
    public MatieresController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    /// <summary>Liste les matières de l'établissement courant. Requiert la permission "matiere.consulter".</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>La liste des matières correspondantes.</returns>
    [HttpGet]
    [RequierPermission("matiere.consulter")]
    public async Task<ActionResult<IReadOnlyList<MatiereDto>>> ObtenirListe(CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new ObtenirMatieresQuery(_utilisateurCourant.EtablissementId!.Value), ct);
        return Ok(resultat);
    }

    /// <summary>Enregistre une nouvelle matière. Requiert la permission "matiere.creer".</summary>
    /// <param name="requete">Les données de la matière à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'identifiant de la matière créée.</returns>
    [HttpPost]
    [RequierPermission("matiere.creer")]
    public async Task<ActionResult<Guid>> Creer(CreerMatiereRequeteApi requete, CancellationToken ct)
    {
        var commande = new CreerMatiereCommand(_utilisateurCourant.EtablissementId!.Value, requete.Nom, requete.Code);
        var id = await _mediateur.Send(commande, ct);
        return CreatedAtAction(nameof(ObtenirListe), new { id }, id);
    }
}

/// <summary>Corps de la requête pour créer une nouvelle matière.</summary>
/// <param name="Nom">Nom de la matière.</param>
/// <param name="Code">Code optionnel d'identification de la matière (ex. "FR", "MATH", "SCI").</param>
public sealed record CreerMatiereRequeteApi(string Nom, string? Code);
