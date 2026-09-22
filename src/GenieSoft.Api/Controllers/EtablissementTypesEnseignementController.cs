using GenieSoft.Api.Authorization;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.EtablissementTypesEnseignement.Commands.ActiverTypeEnseignement;
using GenieSoft.Application.EtablissementTypesEnseignement.Queries.ObtenirTypesEnseignementActifs;
using GenieSoft.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Gère l'activation des types d'enseignement (Général/Professionnel) pour l'établissement.</summary>
[ApiController]
[Route("api/etablissement-types-enseignement")]
public sealed class EtablissementTypesEnseignementController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    /// <summary>Initialise une nouvelle instance de <see cref="EtablissementTypesEnseignementController"/>.</summary>
    public EtablissementTypesEnseignementController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    /// <summary>Liste les types d'enseignement actifs de l'établissement courant. Requiert la permission "etablissement_type_enseignement.consulter".</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>La liste des types d'enseignement actifs.</returns>
    [HttpGet]
    [RequierPermission("etablissement_type_enseignement.consulter")]
    public async Task<ActionResult<IReadOnlyList<TypeEnseignementActifDto>>> ObtenirListe(CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new ObtenirTypesEnseignementActifsQuery(_utilisateurCourant.EtablissementId!.Value), ct);
        return Ok(resultat);
    }

    /// <summary>Active un type d'enseignement pour l'établissement courant. Requiert la permission "etablissement_type_enseignement.creer".</summary>
    /// <param name="requete">Les données du type d'enseignement à activer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'identifiant de l'activation créée.</returns>
    [HttpPost]
    [RequierPermission("etablissement_type_enseignement.creer")]
    public async Task<ActionResult<Guid>> Activer(ActiverTypeEnseignementRequeteApi requete, CancellationToken ct)
    {
        var commande = new ActiverTypeEnseignementCommand(_utilisateurCourant.EtablissementId!.Value, requete.TypeEnseignement);
        var id = await _mediateur.Send(commande, ct);
        return CreatedAtAction(nameof(ObtenirListe), new { id }, id);
    }
}

/// <summary>Corps de la requête pour activer un type d'enseignement.</summary>
/// <param name="TypeEnseignement">Le type d'enseignement à activer.</param>
public sealed record ActiverTypeEnseignementRequeteApi(TypeEnseignement TypeEnseignement);
