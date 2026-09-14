using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.DocumentsEleve.Commands.CreerDocumentEleve;

public sealed class CreerDocumentEleveHandler : IRequestHandler<CreerDocumentEleveCommand, Guid>
{
    private readonly IDocumentEleveRepository _documents;
    private readonly IEleveRepository _eleves;
    private readonly ITypeDocumentRepository _types;
    private readonly IUnitOfWork _uow;

    public CreerDocumentEleveHandler(IDocumentEleveRepository documents, IEleveRepository eleves, ITypeDocumentRepository types, IUnitOfWork uow)
    {
        _documents = documents;
        _eleves = eleves;
        _types = types;
        _uow = uow;
    }

    public async Task<Guid> Handle(CreerDocumentEleveCommand request, CancellationToken ct)
    {
        var eleve = await _eleves.ObtenirParIdAsync(request.EleveId, request.EtablissementId, ct);
        if (eleve is null)
            throw new RessourceReferenceeIntrouvableException("élève");

        var typeDocument = await _types.ObtenirParIdAsync(request.TypeDocumentId, ct);
        if (typeDocument is null || (!typeDocument.Systeme && typeDocument.EtablissementId != request.EtablissementId))
            throw new RessourceReferenceeIntrouvableException("type de document");

        var document = new DocumentEleve(request.EtablissementId, request.EleveId, request.TypeDocumentId, request.Fourni, request.CheminFichier);

        _documents.Ajouter(document);
        await _uow.EnregistrerAsync(ct);

        return document.Id;
    }
}
