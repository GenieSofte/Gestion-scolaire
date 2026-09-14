using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.DocumentsGeneres.Queries.ObtenirDocumentsGeneres;

public sealed class ObtenirDocumentsGeneresHandler : IRequestHandler<ObtenirDocumentsGeneresQuery, IReadOnlyList<DocumentGenereDto>>
{
    private readonly IDocumentGenereRepository _documents;

    public ObtenirDocumentsGeneresHandler(IDocumentGenereRepository documents) => _documents = documents;

    public async Task<IReadOnlyList<DocumentGenereDto>> Handle(ObtenirDocumentsGeneresQuery request, CancellationToken ct)
    {
        var documents = (await _documents.ObtenirTousAsync(request.EtablissementId, ct))
            .Where(d => !request.EleveId.HasValue || d.EleveId == request.EleveId);

        return documents
            .Select(d => new DocumentGenereDto(d.Id, d.EleveId, d.TypeDocument, d.CheminFichier, d.GenereLe, d.GenerePar))
            .ToList();
    }
}
