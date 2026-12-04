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
    private readonly IAnneeScolaireRepository? _annees;
    private readonly IEnseignantRepository _enseignants;

    public CreerDepenseHandler(
        IDepenseRepository depenses, ICategorieDepenseRepository categories, IModePaiementRepository modesPaiement,
        IJournalAuditRepository journalAudit, IUnitOfWork uow, IEnseignantRepository enseignants, IAnneeScolaireRepository? annees = null)
    {
        _depenses = depenses;
        _categories = categories;
        _modesPaiement = modesPaiement;
        _journalAudit = journalAudit;
        _uow = uow;
        _annees = annees;
        _enseignants = enseignants;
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

        // Salaire (spec 2026-11-03) : l'enseignant payé doit être de l'école ; le domaine vérifie la catégorie, le mois et les heures.
        if (request.EnseignantId is { } enseignantId
            && await _enseignants.ObtenirParIdAsync(enseignantId, request.EtablissementId, ct) is null)
            throw new RessourceReferenceeIntrouvableException("enseignant");

        var maintenant = DateTime.UtcNow;

        var depense = new Depense(
            request.EtablissementId, request.CategorieDepenseId, request.ModePaiementId, request.Montant, request.DateDepense,
            request.Fournisseur, request.ReferenceFacture, request.CheminJustificatif, request.Description, request.EnregistrePar,
            request.EnseignantId, request.MoisPaye, request.NombreHeures);
        // Travail 12c : rattachée à l'année qui couvre sa date.
        if (_annees is not null)
            depense.RattacherAnnee(AnneeScolaire.Active(await _annees.ObtenirToutesAsync(request.EtablissementId, ct), request.DateDepense)?.Id);
        _depenses.Ajouter(depense);

        if (request.EnregistrePar is { } enregistrePar && enregistrePar != Guid.Empty)
        {
            var nouvellesValeurs = JsonSerializer.Serialize(new
            {
                depense.Montant,
                depense.CategorieDepenseId,
                depense.Fournisseur,
                depense.EnseignantId,
                depense.MoisPaye,
            });
            _journalAudit.Ajouter(new GenieSoft.Domain.Entities.JournalAudit(
                request.EtablissementId, enregistrePar, ActionsAudit.Creation, maintenant,
                ModulesAudit.Depense, nameof(Depense), depense.Id, null, nouvellesValeurs));
        }

        await _uow.EnregistrerAsync(ct);

        return depense.Id;
    }
}
