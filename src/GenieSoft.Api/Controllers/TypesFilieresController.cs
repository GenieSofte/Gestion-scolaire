using GenieSoft.Api.Authorization;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.TypesFilieres.Commands.CreerTypeFiliere;
using GenieSoft.Application.TypesFilieres.Queries.ObtenirTypesFilieres;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Gère les types de filières (général, technique, professionnelle, etc.) utilisables dans l'établissement.</summary>
[ApiController]
[Route("api/types-filieres")]
public sealed class TypesFilieresController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    /// <summary>Initialise une nouvelle instance de <see cref="TypesFilieresController"/>.</summary>
    public TypesFilieresController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    /// <summary>Liste tous les types de filières de l'établissement courant. Nécessite la permission 'type_filiere.consulter'.</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>La liste des types de filières.</returns>
    [HttpGet]
    [RequierPermission("type_filiere.consulter")]
    public async Task<ActionResult<IReadOnlyList<TypeFiliereDto>>> ObtenirListe(CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new ObtenirTypesFilieresQuery(_utilisateurCourant.EtablissementId), ct);
        return Ok(resultat);
    }

    /// <summary>Crée un nouveau type de filière. Nécessite la permission 'type_filiere.creer'.</summary>
    /// <param name="requete">Les données du type de filière à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'identifiant du type de filière créé.</returns>
    [HttpPost]
    [RequierPermission("type_filiere.creer")]
    public async Task<ActionResult<Guid>> Creer(CreerTypeFiliereRequeteApi requete, CancellationToken ct)
    {
        var commande = new CreerTypeFiliereCommand(requete.Code, requete.Nom, Systeme: false, _utilisateurCourant.EtablissementId);
        var id = await _mediateur.Send(commande, ct);
        return CreatedAtAction(nameof(ObtenirListe), new { id }, id);
    }
}

/// <summary>Corps de la requête pour créer un type de filière.</summary>
/// <param name="Code">Code unique du type de filière (ex. "GEN", "TEC", "PROF").</param>
/// <param name="Nom">Nom du type de filière (ex. "Général", "Technique", "Professionnelle").</param>
public sealed record CreerTypeFiliereRequeteApi(string Code, string Nom);
