using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.CategoriesDepense.Commands.CreerCategorieDepense;

/// <summary>Vérifie l'unicité du nom (insensible à la casse/espaces, parmi les catégories non
/// archivées visibles de l'établissement) — même raisonnement que CreerModePaiementHandler.</summary>
public sealed class CreerCategorieDepenseHandler : IRequestHandler<CreerCategorieDepenseCommand, Guid>
{
    private readonly ICategorieDepenseRepository _categories;
    private readonly IUnitOfWork _uow;

    public CreerCategorieDepenseHandler(ICategorieDepenseRepository categories, IUnitOfWork uow)
    {
        _categories = categories;
        _uow = uow;
    }

    public async Task<Guid> Handle(CreerCategorieDepenseCommand request, CancellationToken ct)
    {
        var existantes = await _categories.ObtenirTousAsync(request.EtablissementId, ct);
        var nomNormalise = NormaliserNom(request.Nom);
        if (existantes.Any(c => !c.EstSupprime && NormaliserNom(c.Nom) == nomNormalise))
            throw new ErreurValidationException([$"Une catégorie de dépense nommée « {request.Nom.Trim()} » existe déjà."]);

        var categorie = new CategorieDepense(request.Nom, request.Systeme, request.EtablissementId);

        _categories.Ajouter(categorie);
        await _uow.EnregistrerAsync(ct);

        return categorie.Id;
    }

    private static string NormaliserNom(string nom) => string.Join(' ', nom.Split(' ', StringSplitOptions.RemoveEmptyEntries)).ToUpperInvariant();
}
