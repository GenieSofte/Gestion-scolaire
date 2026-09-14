using GenieSoft.Api.Authorization;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.TypesSanction.Commands.CreerTypeSanction;
using GenieSoft.Application.TypesSanction.Queries.ObtenirTypesSanction;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Gère les types de sanctions (avertissement, retenue, exclusion, etc.) applicables suite à des incidents.</summary>
[ApiController]
[Route("api/types-sanction")]
public sealed class TypesSanctionController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    /// <summary>Initialise une nouvelle instance de <see cref="TypesSanctionController"/>.</summary>
    public TypesSanctionController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    /// <summary>Liste tous les types de sanctions de l'établissement courant. Nécessite la permission 'type_sanction.consulter'.</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>La liste des types de sanctions.</returns>
    [HttpGet]
    [RequierPermission("type_sanction.consulter")]
    public async Task<ActionResult<IReadOnlyList<TypeSanctionDto>>> ObtenirListe(CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new ObtenirTypesSanctionQuery(_utilisateurCourant.EtablissementId), ct);
        return Ok(resultat);
    }

    /// <summary>Crée un nouveau type de sanction. Nécessite la permission 'type_sanction.creer'.</summary>
    /// <param name="requete">Les données du type de sanction à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'identifiant du type de sanction créé.</returns>
    [HttpPost]
    [RequierPermission("type_sanction.creer")]
    public async Task<ActionResult<Guid>> Creer(CreerTypeSanctionRequeteApi requete, CancellationToken ct)
    {
        var commande = new CreerTypeSanctionCommand(requete.Code, requete.Libelle, Systeme: false, _utilisateurCourant.EtablissementId!.Value);
        var id = await _mediateur.Send(commande, ct);
        return CreatedAtAction(nameof(ObtenirListe), new { id }, id);
    }
}

/// <summary>Corps de la requête pour créer un type de sanction.</summary>
/// <param name="Code">Code unique du type de sanction (ex. "AVT", "RET", "EXCL").</param>
/// <param name="Libelle">Libellé descriptif du type de sanction (ex. "Avertissement", "Retenue", "Exclusion").</param>
public sealed record CreerTypeSanctionRequeteApi(string Code, string Libelle);
