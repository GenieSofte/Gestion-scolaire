using GenieSoft.Api.Authorization;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.GrillesTarifaires.Commands.CreerGrilleTarifaire;
using GenieSoft.Application.GrillesTarifaires.Queries.ObtenirGrillesTarifaires;
using GenieSoft.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Gère la grille tarifaire de l'établissement (montants par défaut selon secteur et type d'enseignement).</summary>
[ApiController]
[Route("api/grilles-tarifaires")]
public sealed class GrillesTarifairesController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    /// <summary>Initialise une nouvelle instance de <see cref="GrillesTarifairesController"/>.</summary>
    public GrillesTarifairesController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    /// <summary>Liste les grilles tarifaires de l'établissement courant. Requiert la permission "grille_tarifaire.consulter".</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>La liste des grilles tarifaires.</returns>
    [HttpGet]
    [RequierPermission("grille_tarifaire.consulter")]
    public async Task<ActionResult<IReadOnlyList<GrilleTarifaireDto>>> ObtenirListe(CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new ObtenirGrillesTarifairesQuery(_utilisateurCourant.EtablissementId!.Value), ct);
        return Ok(resultat);
    }

    /// <summary>Enregistre une nouvelle grille tarifaire pour l'établissement courant. Requiert la permission "grille_tarifaire.creer".</summary>
    /// <param name="requete">Les données de la grille tarifaire à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'identifiant de la grille tarifaire créée.</returns>
    [HttpPost]
    [RequierPermission("grille_tarifaire.creer")]
    public async Task<ActionResult<Guid>> Creer(CreerGrilleTarifaireRequeteApi requete, CancellationToken ct)
    {
        var commande = new CreerGrilleTarifaireCommand(
            _utilisateurCourant.EtablissementId!.Value, requete.TypeFraisId, requete.PeriodeFraisId, requete.Secteur, requete.TypeEnseignement, requete.Montant);
        var id = await _mediateur.Send(commande, ct);
        return CreatedAtAction(nameof(ObtenirListe), new { id }, id);
    }
}

/// <summary>Corps de la requête pour créer une grille tarifaire.</summary>
public sealed record CreerGrilleTarifaireRequeteApi(Guid TypeFraisId, Guid PeriodeFraisId, Secteur Secteur, TypeEnseignement TypeEnseignement, decimal Montant);
