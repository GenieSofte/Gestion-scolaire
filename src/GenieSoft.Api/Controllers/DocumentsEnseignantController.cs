using GenieSoft.Api.Authorization;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.Enseignants.Commands.DeposerDocumentEnseignant;
using GenieSoft.Application.Enseignants.Queries.ObtenirContenuDocumentEnseignant;
using GenieSoft.Application.Enseignants.Queries.ObtenirDocumentsEnseignant;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Gère les documents déposés pour un enseignant (diplôme, contrat de
/// travail...). Contenu binaire stocké en base — voir DocumentEnseignant.</summary>
[ApiController]
[Route("api/enseignants/{enseignantId:guid}/documents")]
public sealed class DocumentsEnseignantController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    /// <summary>Initialise une nouvelle instance de <see cref="DocumentsEnseignantController"/>.</summary>
    public DocumentsEnseignantController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    /// <summary>Liste les documents déposés pour un enseignant (métadonnées seulement, sans le
    /// contenu binaire). Requiert la permission "document_enseignant.consulter".</summary>
    [HttpGet]
    [RequierPermission("document_enseignant.consulter")]
    public async Task<ActionResult<IReadOnlyList<DocumentEnseignantDto>>> ObtenirListe(Guid enseignantId, CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new ObtenirDocumentsEnseignantQuery(_utilisateurCourant.EtablissementId!.Value, enseignantId), ct);
        return Ok(resultat);
    }

    /// <summary>Dépose un document pour un enseignant (multipart/form-data). Un document déjà
    /// présent pour ce type est remplacé. Requiert la permission "document_enseignant.creer".</summary>
    /// <param name="enseignantId">Identifiant de l'enseignant.</param>
    /// <param name="type">Type de document (ex. "diplome", "contrat_travail").</param>
    /// <param name="fichier">Le fichier déposé (10 Mo maximum).</param>
    /// <param name="ct">Jeton d'annulation.</param>
    [HttpPost]
    [RequierPermission("document_enseignant.creer")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(10 * 1024 * 1024)]
    public async Task<ActionResult<Guid>> Deposer(Guid enseignantId, [FromForm] string type, IFormFile fichier, CancellationToken ct)
    {
        await using var flux = new MemoryStream();
        await fichier.CopyToAsync(flux, ct);

        var commande = new DeposerDocumentEnseignantCommand(
            _utilisateurCourant.EtablissementId!.Value, enseignantId, type, fichier.FileName, fichier.ContentType, flux.ToArray());
        var documentId = await _mediateur.Send(commande, ct);
        return Ok(documentId);
    }

    /// <summary>Télécharge le contenu binaire d'un document. Requiert la permission
    /// "document_enseignant.consulter".</summary>
    [HttpGet("{documentId:guid}/contenu")]
    [RequierPermission("document_enseignant.consulter")]
    public async Task<IActionResult> TelechargerContenu(Guid enseignantId, Guid documentId, CancellationToken ct)
    {
        var resultat = await _mediateur.Send(
            new ObtenirContenuDocumentEnseignantQuery(_utilisateurCourant.EtablissementId!.Value, enseignantId, documentId), ct);
        return File(resultat.Contenu, resultat.TypeContenu, resultat.NomFichier);
    }
}
