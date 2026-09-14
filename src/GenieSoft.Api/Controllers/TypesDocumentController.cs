using GenieSoft.Api.Authorization;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.TypesDocument.Commands.CreerTypeDocument;
using GenieSoft.Application.TypesDocument.Queries.ObtenirTypesDocument;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Gère les types de documents (certificats, attestations, rapports, etc.) utilisables dans l'établissement.</summary>
[ApiController]
[Route("api/types-document")]
public sealed class TypesDocumentController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    /// <summary>Initialise une nouvelle instance de <see cref="TypesDocumentController"/>.</summary>
    public TypesDocumentController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    /// <summary>Liste tous les types de documents de l'établissement courant. Nécessite la permission 'type_document.consulter'.</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>La liste des types de documents.</returns>
    [HttpGet]
    [RequierPermission("type_document.consulter")]
    public async Task<ActionResult<IReadOnlyList<TypeDocumentDto>>> ObtenirListe(CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new ObtenirTypesDocumentQuery(_utilisateurCourant.EtablissementId), ct);
        return Ok(resultat);
    }

    /// <summary>Crée un nouveau type de document. Nécessite la permission 'type_document.creer'.</summary>
    /// <param name="requete">Les données du type de document à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'identifiant du type de document créé.</returns>
    [HttpPost]
    [RequierPermission("type_document.creer")]
    public async Task<ActionResult<Guid>> Creer(CreerTypeDocumentRequeteApi requete, CancellationToken ct)
    {
        var commande = new CreerTypeDocumentCommand(requete.Nom, requete.Obligatoire, Systeme: false, _utilisateurCourant.EtablissementId);
        var id = await _mediateur.Send(commande, ct);
        return CreatedAtAction(nameof(ObtenirListe), new { id }, id);
    }
}

/// <summary>Corps de la requête pour créer un type de document.</summary>
/// <param name="Nom">Nom du type de document (ex. "Certificat de scolarité", "Attestation de réussite").</param>
/// <param name="Obligatoire">Indique si ce type de document est obligatoire pour tous les élèves.</param>
public sealed record CreerTypeDocumentRequeteApi(string Nom, bool Obligatoire);
