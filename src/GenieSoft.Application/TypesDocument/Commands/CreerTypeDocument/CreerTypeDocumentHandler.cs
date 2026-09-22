using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.TypesDocument.Commands.CreerTypeDocument;

public sealed class CreerTypeDocumentHandler : IRequestHandler<CreerTypeDocumentCommand, Guid>
{
    private readonly ITypeDocumentRepository _typesDocument;
    private readonly IUnitOfWork _uow;

    public CreerTypeDocumentHandler(ITypeDocumentRepository typesDocument, IUnitOfWork uow)
    {
        _typesDocument = typesDocument;
        _uow = uow;
    }

    public async Task<Guid> Handle(CreerTypeDocumentCommand request, CancellationToken ct)
    {
        var type = new TypeDocument(request.Nom, request.Obligatoire, request.Systeme, request.EtablissementId);

        _typesDocument.Ajouter(type);
        await _uow.EnregistrerAsync(ct);

        return type.Id;
    }
}
