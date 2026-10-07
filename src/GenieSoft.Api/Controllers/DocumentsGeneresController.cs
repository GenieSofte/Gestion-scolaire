using GenieSoft.Api.Authorization;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.DocumentsGeneres.Commands.CreerDocumentGenere;
using GenieSoft.Application.DocumentsGeneres.Commands.SupprimerDocumentGenere;
using GenieSoft.Application.DocumentsGeneres.Queries.ObtenirDocumentsGeneres;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Gère les documents générés par le système pour les élèves (certificats, attestations, etc.).</summary>
[ApiController]
[Route("api/documents-generes")]
public sealed class DocumentsGeneresController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    /// <summary>Initialise une nouvelle instance de <see cref="DocumentsGeneresController"/>.</summary>
    public DocumentsGeneresController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    /// <summary>Liste les documents générés de l'établissement courant, avec filtre optionnel par élève.</summary>
    /// <param name="eleveId">Identifiant de l'élève pour filtrer les résultats (optionnel).</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>La liste des documents générés correspondants.</returns>
    [HttpGet]
    [RequierPermission("document_genere.consulter")]
    public async Task<ActionResult<IReadOnlyList<DocumentGenereDto>>> ObtenirListe([FromQuery] Guid? eleveId, CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new ObtenirDocumentsGeneresQuery(_utilisateurCourant.EtablissementId!.Value, eleveId), ct);
        return Ok(resultat);
    }

    /// <summary>Enregistre la génération d'un nouveau document pour un élève. Retourne 404 si l'élève n'existe pas dans l'établissement courant.</summary>
    /// <param name="requete">Les données du document à générer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'identifiant du document généré créé.</returns>
    [HttpPost]
    [RequierPermission("document_genere.creer")]
    public async Task<ActionResult<Guid>> Creer(CreerDocumentGenereRequeteApi requete, CancellationToken ct)
    {
        var commande = new CreerDocumentGenereCommand(
            _utilisateurCourant.EtablissementId!.Value, requete.EleveId, requete.TypeDocument, _utilisateurCourant.UtilisateurId!.Value);
        var id = await _mediateur.Send(commande, ct);
        return CreatedAtAction(nameof(ObtenirListe), new { id }, id);
    }

    /// <summary>Supprime définitivement un document généré (attestation/certificat/carte scolaire). Retourne 404
    /// si le document n'existe pas dans l'établissement courant.</summary>
    /// <param name="id">Identifiant du document généré à supprimer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    [HttpDelete("{id:guid}")]
    [RequierPermission("document_genere.supprimer")]
    public async Task<IActionResult> Supprimer(Guid id, CancellationToken ct)
    {
        await _mediateur.Send(new SupprimerDocumentGenereCommand(_utilisateurCourant.EtablissementId!.Value, id), ct);
        return NoContent();
    }
}

/// <summary>Corps de la requête pour générer un nouveau document.</summary>
/// <param name="EleveId">Identifiant de l'élève concerné.</param>
/// <param name="TypeDocument">Type de document à générer (ex. "certificat_scolarite", "attestation_reussite").</param>
public sealed record CreerDocumentGenereRequeteApi(Guid EleveId, string TypeDocument);
