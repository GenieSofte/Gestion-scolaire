using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Enseignants.Queries.ObtenirContenuDocumentEnseignant;

public sealed class ObtenirContenuDocumentEnseignantHandler : IRequestHandler<ObtenirContenuDocumentEnseignantQuery, DocumentEnseignantContenuDto>
{
    private readonly IDocumentEnseignantRepository _documents;
    private readonly IStockageDocuments? _stockage;

    public ObtenirContenuDocumentEnseignantHandler(IDocumentEnseignantRepository documents, IStockageDocuments? stockage = null)
    {
        _documents = documents;
        _stockage = stockage;
    }

    public async Task<DocumentEnseignantContenuDto> Handle(ObtenirContenuDocumentEnseignantQuery request, CancellationToken ct)
    {
        var document = await _documents.ObtenirParIdAsync(request.DocumentId, request.EtablissementId, ct);
        if (document is null || document.EnseignantId != request.EnseignantId)
            throw new RessourceReferenceeIntrouvableException("document enseignant");

        // Travail 13c : le contenu vit dans le stockage de fichiers quand la base n'en garde que la clé.
        var contenu = document.CleStockage is { } cle && _stockage is not null ? await _stockage.LireAsync(cle, ct) : document.Contenu;
        return new DocumentEnseignantContenuDto(document.NomFichier, document.TypeContenu, contenu);
    }
}
