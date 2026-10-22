using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.CategoriesDepense.Commands.ArchiverCategorieDepense;

/// <summary>Archive (supprime logiquement) une catégorie de dépense personnalisée. Une catégorie
/// système ne peut pas être archivée par un établissement — même raisonnement qu'ArchiverModePaiementHandler.</summary>
public sealed class ArchiverCategorieDepenseHandler : IRequestHandler<ArchiverCategorieDepenseCommand, Unit>
{
    private readonly ICategorieDepenseRepository _categories;
    private readonly IDateTimeProvider _horloge;
    private readonly IUnitOfWork _uow;

    public ArchiverCategorieDepenseHandler(ICategorieDepenseRepository categories, IDateTimeProvider horloge, IUnitOfWork uow)
    {
        _categories = categories;
        _horloge = horloge;
        _uow = uow;
    }

    public async Task<Unit> Handle(ArchiverCategorieDepenseCommand request, CancellationToken ct)
    {
        var categorie = await _categories.ObtenirParIdAsync(request.CategorieDepenseId, ct);
        if (categorie is null || (!categorie.Systeme && categorie.EtablissementId != request.EtablissementId))
            throw new RessourceReferenceeIntrouvableException("catégorie de dépense");

        if (categorie.Systeme)
            throw new ErreurValidationException([$"« {categorie.Nom} » est une catégorie fournie par GénieSchool et ne peut pas être archivée."]);

        categorie.MarquerSupprime(request.UtilisateurId, _horloge.Maintenant);
        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
