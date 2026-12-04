using GenieSoft.Api.Authorization;
using GenieSoft.Application.CategoriesDepense.Commands.ArchiverCategorieDepense;
using GenieSoft.Application.CategoriesDepense.Commands.CreerCategorieDepense;
using GenieSoft.Application.CategoriesDepense.Queries.ObtenirCategoriesDepense;
using GenieSoft.Application.Common.Interfaces;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Gère les catégories de dépense de l'établissement (eau, électricité, travaux…).</summary>
[ApiController]
[Route("api/categories-depense")]
public sealed class CategoriesDepenseController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    /// <summary>Construit le contrôleur avec ses dépendances injectées.</summary>
    public CategoriesDepenseController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    /// <summary>Liste les catégories de dépense de l'établissement courant. Requiert la permission "categorie_depense.consulter".</summary>
    [HttpGet]
    [RequierPermission("categorie_depense.consulter")]
    public async Task<ActionResult<IReadOnlyList<CategorieDepenseDto>>> ObtenirListe(CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new ObtenirCategoriesDepenseQuery(_utilisateurCourant.EtablissementId!.Value), ct);
        return Ok(resultat);
    }

    /// <summary>Crée une nouvelle catégorie de dépense. Requiert la permission "categorie_depense.creer".</summary>
    [HttpPost]
    [RequierPermission("categorie_depense.creer")]
    public async Task<ActionResult<Guid>> Creer(CreerCategorieDepenseRequeteApi requete, CancellationToken ct)
    {
        var commande = new CreerCategorieDepenseCommand(requete.Nom, Systeme: false, _utilisateurCourant.EtablissementId!.Value);
        var id = await _mediateur.Send(commande, ct);
        return CreatedAtAction(nameof(ObtenirListe), new { id }, id);
    }

    /// <summary>Archive (supprime logiquement) une catégorie de dépense personnalisée. Requiert la permission "categorie_depense.archiver".</summary>
    [HttpDelete("{id:guid}")]
    [RequierPermission("categorie_depense.archiver")]
    public async Task<IActionResult> Archiver(Guid id, CancellationToken ct)
    {
        var commande = new ArchiverCategorieDepenseCommand(_utilisateurCourant.EtablissementId!.Value, id, _utilisateurCourant.UtilisateurId);
        await _mediateur.Send(commande, ct);
        return NoContent();
    }
}

/// <summary>Corps de la requête pour créer une nouvelle catégorie de dépense.</summary>
/// <param name="Nom">Nom de la catégorie (ex. "Eau", "Électricité", "Travaux").</param>
public sealed record CreerCategorieDepenseRequeteApi(string Nom);
