using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Enseignants.Queries.ObtenirDocumentsEnseignant;

public sealed class ObtenirDocumentsEnseignantHandler : IRequestHandler<ObtenirDocumentsEnseignantQuery, IReadOnlyList<DocumentEnseignantDto>>
{
    private readonly IDocumentEnseignantRepository _documents;

    public ObtenirDocumentsEnseignantHandler(IDocumentEnseignantRepository documents) => _documents = documents;

    public async Task<IReadOnlyList<DocumentEnseignantDto>> Handle(ObtenirDocumentsEnseignantQuery request, CancellationToken ct)
    {
        var documents = await _documents.ObtenirParEnseignantAsync(request.EnseignantId, request.EtablissementId, ct);
        return documents
            .Select(d => new DocumentEnseignantDto(d.Id, d.Type, d.NomFichier, d.TypeContenu, d.Contenu.Length, d.DateCreation))
            .ToList();
    }
}
