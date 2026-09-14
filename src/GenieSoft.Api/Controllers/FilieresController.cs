using GenieSoft.Api.Authorization;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.Filieres.Commands.CreerFiliere;
using GenieSoft.Application.Filieres.Queries.ObtenirFilieres;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Gère les filières d'études proposées par l'établissement.</summary>
[ApiController]
[Route("api/filieres")]
public sealed class FilieresController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    /// <summary>Initialise une nouvelle instance de <see cref="FilieresController"/>.</summary>
    public FilieresController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    /// <summary>Liste les filières de l'établissement courant. Requiert la permission "filiere.consulter".</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>La liste des filières correspondantes.</returns>
    [HttpGet]
    [RequierPermission("filiere.consulter")]
    public async Task<ActionResult<IReadOnlyList<FiliereDto>>> ObtenirListe(CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new ObtenirFilieresQuery(_utilisateurCourant.EtablissementId!.Value), ct);
        return Ok(resultat);
    }

    /// <summary>Enregistre une nouvelle filière dans l'établissement courant. Requiert la permission "filiere.creer".</summary>
    /// <param name="requete">Les données de la filière à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'identifiant de la filière créée.</returns>
    [HttpPost]
    [RequierPermission("filiere.creer")]
    public async Task<ActionResult<Guid>> Creer(CreerFiliereRequeteApi requete, CancellationToken ct)
    {
        var commande = new CreerFiliereCommand(_utilisateurCourant.EtablissementId!.Value, requete.Nom, requete.TypeFiliereId);
        var id = await _mediateur.Send(commande, ct);
        return CreatedAtAction(nameof(ObtenirListe), new { id }, id);
    }
}

/// <summary>Corps de la requête pour créer une filière.</summary>
/// <param name="Nom">Nom de la filière.</param>
/// <param name="TypeFiliereId">Identifiant du type de filière.</param>
public sealed record CreerFiliereRequeteApi(string Nom, Guid TypeFiliereId);
