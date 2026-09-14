using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.TypesDocument.Commands.CreerTypeDocument;

public sealed class CreerTypeDocumentHandler : IRequestHandler<CreerTypeDocumentCommand, Guid>
{
    private readonly ITypeDocumentRepository _types;
    private readonly IUnitOfWork _uow;

    public CreerTypeDocumentHandler(ITypeDocumentRepository types, IUnitOfWork uow)
    {
        _types = types;
        _uow = uow;
    }

    public async Task<Guid> Handle(CreerTypeDocumentCommand request, CancellationToken ct)
    {
        var typeDocument = new TypeDocument(request.Nom, request.Obligatoire, request.Systeme, request.EtablissementId);

        _types.Ajouter(typeDocument);
        await _uow.EnregistrerAsync(ct);

        return typeDocument.Id;
    }
}
