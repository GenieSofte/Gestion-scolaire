using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.DocumentsEleve.Queries.ObtenirDocumentsEleve;

public sealed class ObtenirDocumentsEleveHandler : IRequestHandler<ObtenirDocumentsEleveQuery, IReadOnlyList<DocumentEleveDto>>
{
    private readonly IDocumentEleveRepository _documents;

    public ObtenirDocumentsEleveHandler(IDocumentEleveRepository documents) => _documents = documents;

    public async Task<IReadOnlyList<DocumentEleveDto>> Handle(ObtenirDocumentsEleveQuery request, CancellationToken ct)
    {
        var documents = await _documents.ObtenirTousAsync(request.EtablissementId, ct);
        return documents.Select(d => new DocumentEleveDto(d.Id, d.EleveId, d.TypeDocumentId, d.Fourni, d.CheminFichier)).ToList();
    }
}
