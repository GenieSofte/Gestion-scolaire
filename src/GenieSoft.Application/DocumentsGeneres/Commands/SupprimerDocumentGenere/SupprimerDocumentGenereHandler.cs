using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.DocumentsGeneres.Commands.SupprimerDocumentGenere;

/// <summary>Suppression définitive d'un document généré (attestation/certificat/carte scolaire) — jamais pour un
/// reçu ou un bulletin : ceux-ci viennent de modules dont ils sont la source de vérité (Finances/Notes) et se
/// gèrent/s'annulent là-bas, pas depuis cet écran de consultation agrégée (audit 2026-10-07).</summary>
public sealed class SupprimerDocumentGenereHandler : IRequestHandler<SupprimerDocumentGenereCommand, Unit>
{
    private readonly IDocumentGenereRepository _documents;
    private readonly IUnitOfWork _uow;

    public SupprimerDocumentGenereHandler(IDocumentGenereRepository documents, IUnitOfWork uow)
    {
        _documents = documents;
        _uow = uow;
    }

    public async Task<Unit> Handle(SupprimerDocumentGenereCommand request, CancellationToken ct)
    {
        var document = await _documents.ObtenirParIdAsync(request.DocumentId, request.EtablissementId, ct);
        if (document is null)
            throw new RessourceReferenceeIntrouvableException("document généré");

        _documents.Supprimer(document);
        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
