using GenieSoft.Api.Authorization;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.DocumentsEleve.Commands.CreerDocumentEleve;
using GenieSoft.Application.DocumentsEleve.Queries.ObtenirDocumentsEleve;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Gère les documents spécifiques à chaque élève (pièces justificatives, certificats personnels, etc.).</summary>
[ApiController]
[Route("api/documents-eleve")]
public sealed class DocumentsEleveController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    /// <summary>Initialise une nouvelle instance de <see cref="DocumentsEleveController"/>.</summary>
    public DocumentsEleveController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    /// <summary>Liste les documents élève de l'établissement courant. Requiert la permission "document_eleve.consulter".</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>La liste des documents élève correspondants.</returns>
    [HttpGet]
    [RequierPermission("document_eleve.consulter")]
    public async Task<ActionResult<IReadOnlyList<DocumentEleveDto>>> ObtenirListe(CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new ObtenirDocumentsEleveQuery(_utilisateurCourant.EtablissementId!.Value), ct);
        return Ok(resultat);
    }

    /// <summary>Enregistre un nouveau document pour un élève. Retourne 404 si l'élève n'existe pas dans l'établissement courant. Requiert la permission "document_eleve.creer".</summary>
    /// <param name="requete">Les données du document à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'identifiant du document créé.</returns>
    [HttpPost]
    [RequierPermission("document_eleve.creer")]
    public async Task<ActionResult<Guid>> Creer(CreerDocumentEleveRequeteApi requete, CancellationToken ct)
    {
        var commande = new CreerDocumentEleveCommand(_utilisateurCourant.EtablissementId!.Value, requete.EleveId, requete.TypeDocumentId,
            requete.Fourni, requete.CheminFichier);
        var id = await _mediateur.Send(commande, ct);
        return CreatedAtAction(nameof(ObtenirListe), new { id }, id);
    }
}

/// <summary>Corps de la requête pour créer un document élève.</summary>
/// <param name="EleveId">Identifiant de l'élève concerné.</param>
/// <param name="TypeDocumentId">Identifiant du type de document.</param>
/// <param name="Fourni">Indique si le document a été fourni.</param>
/// <param name="CheminFichier">Chemin ou référence du fichier du document (optionnel).</param>
public sealed record CreerDocumentEleveRequeteApi(Guid EleveId, Guid TypeDocumentId, bool Fourni, string? CheminFichier);
