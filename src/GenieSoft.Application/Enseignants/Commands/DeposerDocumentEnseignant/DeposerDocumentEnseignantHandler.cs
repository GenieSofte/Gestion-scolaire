using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Enseignants.Commands.DeposerDocumentEnseignant;

/// <summary>Dépose un document (diplôme, contrat de travail...) pour un
/// enseignant. Un document déjà présent pour ce type est remplacé (au plus
/// un document par type et par enseignant — voir l'index unique
/// DocumentEnseignantConfiguration).</summary>
public sealed class DeposerDocumentEnseignantHandler : IRequestHandler<DeposerDocumentEnseignantCommand, Guid>
{
    private readonly IEnseignantRepository _enseignants;
    private readonly IDocumentEnseignantRepository _documents;
    private readonly IUnitOfWork _uow;

    public DeposerDocumentEnseignantHandler(IEnseignantRepository enseignants, IDocumentEnseignantRepository documents, IUnitOfWork uow)
    {
        _enseignants = enseignants;
        _documents = documents;
        _uow = uow;
    }

    public async Task<Guid> Handle(DeposerDocumentEnseignantCommand request, CancellationToken ct)
    {
        var enseignant = await _enseignants.ObtenirParIdAsync(request.EnseignantId, request.EtablissementId, ct);
        if (enseignant is null)
            throw new RessourceReferenceeIntrouvableException("enseignant");

        var documentExistant = await _documents.ObtenirParTypeAsync(request.EnseignantId, request.Type, request.EtablissementId, ct);
        if (documentExistant is not null)
            _documents.Supprimer(documentExistant);

        var document = new DocumentEnseignant(
            request.EtablissementId, request.EnseignantId, request.Type, request.NomFichier, request.TypeContenu, request.Contenu);
        _documents.Ajouter(document);
        await _uow.EnregistrerAsync(ct);

        return document.Id;
    }
}
