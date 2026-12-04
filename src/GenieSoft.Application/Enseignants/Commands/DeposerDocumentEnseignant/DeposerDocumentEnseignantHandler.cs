using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Interfaces;
using GenieSoft.Domain.Regles;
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
    private readonly IStockageDocuments? _stockage;

    public DeposerDocumentEnseignantHandler(IEnseignantRepository enseignants, IDocumentEnseignantRepository documents, IUnitOfWork uow,
        IStockageDocuments? stockage = null)
    {
        _stockage = stockage;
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

        // Travail 13c : espace par école. Le document remplacé libère sa place.
        var utilise = await _documents.TailleTotaleAsync(request.EtablissementId, ct) - (documentExistant?.Taille ?? 0);
        if (ReglesDocumentEnseignant.MessageQuotaDepasse(utilise, request.Contenu.Length) is { } refus)
            throw new DomainException(refus);

        if (documentExistant is not null)
            _documents.Supprimer(documentExistant);

        var document = new DocumentEnseignant(
            request.EtablissementId, request.EnseignantId, request.Type, request.NomFichier, request.Contenu);
        if (_stockage is { EstActif: true })
            document.ConfierAuStockage(await _stockage.EcrireAsync(request.EtablissementId, document.Empreinte, request.Contenu, ct));
        // shortcut: un fichier remplacé reste sur le disque (pas de comptage de références) ; à purger si l'espace disque devient un souci.
        _documents.Ajouter(document);
        await _uow.EnregistrerAsync(ct);

        return document.Id;
    }
}
