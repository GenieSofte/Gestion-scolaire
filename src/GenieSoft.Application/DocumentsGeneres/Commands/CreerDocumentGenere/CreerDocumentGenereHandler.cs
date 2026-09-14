using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.DocumentsGeneres.Commands.CreerDocumentGenere;

public sealed class CreerDocumentGenereHandler : IRequestHandler<CreerDocumentGenereCommand, Guid>
{
    private readonly IDocumentGenereRepository _documents;
    private readonly IEleveRepository _eleves;
    private readonly IUnitOfWork _uow;

    public CreerDocumentGenereHandler(IDocumentGenereRepository documents, IEleveRepository eleves, IUnitOfWork uow)
    {
        _documents = documents;
        _eleves = eleves;
        _uow = uow;
    }

    public async Task<Guid> Handle(CreerDocumentGenereCommand request, CancellationToken ct)
    {
        var eleve = await _eleves.ObtenirParIdAsync(request.EleveId, request.EtablissementId, ct);
        if (eleve is null)
            throw new RessourceReferenceeIntrouvableException("élève");

        var document = new DocumentGenere(request.EtablissementId, request.EleveId, request.TypeDocument, request.GenerePar);

        _documents.Ajouter(document);
        await _uow.EnregistrerAsync(ct);

        return document.Id;
    }
}
