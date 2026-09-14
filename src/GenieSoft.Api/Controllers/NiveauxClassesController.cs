using GenieSoft.Api.Authorization;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.NiveauxClasses.Commands.CreerNiveauClasse;
using GenieSoft.Application.NiveauxClasses.Queries.ObtenirNiveauxClasses;
using GenieSoft.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Gère les niveaux de classe (grades scolaires) de l'établissement.</summary>
[ApiController]
[Route("api/niveaux-classes")]
public sealed class NiveauxClassesController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    /// <summary>Initialise une nouvelle instance de <see cref="NiveauxClassesController"/>.</summary>
    public NiveauxClassesController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    /// <summary>Liste les niveaux de classe de l'établissement courant. Requiert la permission "niveau_classe.consulter".</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>La liste des niveaux de classe correspondants.</returns>
    [HttpGet]
    [RequierPermission("niveau_classe.consulter")]
    public async Task<ActionResult<IReadOnlyList<NiveauClasseDto>>> ObtenirListe(CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new ObtenirNiveauxClassesQuery(_utilisateurCourant.EtablissementId!.Value), ct);
        return Ok(resultat);
    }

    /// <summary>Enregistre un nouveau niveau de classe. Requiert la permission "niveau_classe.creer".</summary>
    /// <param name="requete">Les données du niveau de classe à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'identifiant du niveau de classe créé.</returns>
    [HttpPost]
    [RequierPermission("niveau_classe.creer")]
    public async Task<ActionResult<Guid>> Creer(CreerNiveauClasseRequeteApi requete, CancellationToken ct)
    {
        var commande = new CreerNiveauClasseCommand(_utilisateurCourant.EtablissementId!.Value, requete.Nom, requete.Cycle);
        var id = await _mediateur.Send(commande, ct);
        return CreatedAtAction(nameof(ObtenirListe), new { id }, id);
    }
}

/// <summary>Corps de la requête pour créer un nouveau niveau de classe.</summary>
/// <param name="Nom">Nom du niveau de classe (ex. "6ème", "5ème", "4ème", "3ème").</param>
/// <param name="Cycle">Cycle auquel appartient ce niveau de classe.</param>
public sealed record CreerNiveauClasseRequeteApi(string Nom, Cycle Cycle);
