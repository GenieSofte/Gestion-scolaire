using System.Text.Json;
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Depenses.Commands.CreerDepense;

public sealed class CreerDepenseHandler : IRequestHandler<CreerDepenseCommand, Guid>
{
    private readonly IDepenseRepository _depenses;
    private readonly ICategorieDepenseRepository _categories;
    private readonly IModePaiementRepository _modesPaiement;
    private readonly IJournalAuditRepository _journalAudit;
    private readonly IUnitOfWork _uow;

    public CreerDepenseHandler(
        IDepenseRepository depenses, ICategorieDepenseRepository categories, IModePaiementRepository modesPaiement,
        IJournalAuditRepository journalAudit, IUnitOfWork uow)
    {
        _depenses = depenses;
        _categories = categories;
        _modesPaiement = modesPaiement;
        _journalAudit = journalAudit;
        _uow = uow;
    }

    public async Task<Guid> Handle(CreerDepenseCommand request, CancellationToken ct)
    {
        var categorie = await _categories.ObtenirParIdAsync(request.CategorieDepenseId, ct);
        if (categorie is null || (!categorie.Systeme && categorie.EtablissementId != request.EtablissementId))
            throw new RessourceReferenceeIntrouvableException("catégorie de dépense");
        if (categorie.EstSupprime)
            throw new ErreurValidationException([$"« {categorie.Nom} » a été archivée et ne peut plus être utilisée pour une nouvelle dépense."]);

        var modePaiement = await _modesPaiement.ObtenirParIdAsync(request.ModePaiementId, ct);
        if (modePaiement is null || (!modePaiement.Systeme && modePaiement.EtablissementId != request.EtablissementId))
            throw new RessourceReferenceeIntrouvableException("mode de paiement");
        if (modePaiement.EstSupprime)
            throw new ErreurValidationException([$"« {modePaiement.Libelle} » a été archivé et ne peut plus être utilisé pour une nouvelle dépense."]);

        var maintenant = DateTime.UtcNow;

        var depense = new Depense(
            request.EtablissementId, request.CategorieDepenseId, request.ModePaiementId, request.Montant, request.DateDepense,
            request.Fournisseur, request.ReferenceFacture, request.CheminJustificatif, request.Description, request.EnregistrePar);
        _depenses.Ajouter(depense);

        if (request.EnregistrePar is { } enregistrePar && enregistrePar != Guid.Empty)
        {
            var nouvellesValeurs = JsonSerializer.Serialize(new
            {
                depense.Montant,
                depense.CategorieDepenseId,
                depense.Fournisseur,
            });
            _journalAudit.Ajouter(new GenieSoft.Domain.Entities.JournalAudit(
                request.EtablissementId, enregistrePar, ActionsAudit.Creation, maintenant,
                ModulesAudit.Depense, nameof(Depense), depense.Id, null, nouvellesValeurs));
        }

        await _uow.EnregistrerAsync(ct);

        return depense.Id;
    }
}
