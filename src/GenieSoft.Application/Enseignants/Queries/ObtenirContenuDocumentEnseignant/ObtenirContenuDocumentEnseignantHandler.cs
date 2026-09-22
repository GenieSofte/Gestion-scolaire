using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Enseignants.Queries.ObtenirContenuDocumentEnseignant;

public sealed class ObtenirContenuDocumentEnseignantHandler : IRequestHandler<ObtenirContenuDocumentEnseignantQuery, DocumentEnseignantContenuDto>
{
    private readonly IDocumentEnseignantRepository _documents;

    public ObtenirContenuDocumentEnseignantHandler(IDocumentEnseignantRepository documents) => _documents = documents;

    public async Task<DocumentEnseignantContenuDto> Handle(ObtenirContenuDocumentEnseignantQuery request, CancellationToken ct)
    {
        var document = await _documents.ObtenirParIdAsync(request.DocumentId, request.EtablissementId, ct);
        if (document is null || document.EnseignantId != request.EnseignantId)
            throw new RessourceReferenceeIntrouvableException("document enseignant");

        return new DocumentEnseignantContenuDto(document.NomFichier, document.TypeContenu, document.Contenu);
    }
}
