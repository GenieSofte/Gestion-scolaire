using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.TypesDocument.Queries.ObtenirTypesDocument;

public sealed class ObtenirTypesDocumentHandler : IRequestHandler<ObtenirTypesDocumentQuery, IReadOnlyList<TypeDocumentDto>>
{
    private readonly ITypeDocumentRepository _typesDocument;

    public ObtenirTypesDocumentHandler(ITypeDocumentRepository typesDocument) => _typesDocument = typesDocument;

    public async Task<IReadOnlyList<TypeDocumentDto>> Handle(ObtenirTypesDocumentQuery request, CancellationToken ct)
    {
        var types = await _typesDocument.ObtenirTousAsync(request.EtablissementId, ct);
        return types
            .Select(t => new TypeDocumentDto(t.Id, t.Nom, t.Obligatoire, t.Systeme))
            .ToList();
    }
}
