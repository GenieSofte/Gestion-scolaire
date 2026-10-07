using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.TypesFrais.Commands.CreerTypeFrais;

/// <summary>Audit équipe pluridisciplinaire dédié à la modale "Assigner des frais" (RAPPORT.md) :
/// vérifie désormais l'unicité du nom (insensible à la casse/espaces, parmi les types non
/// archivés visibles de l'établissement, système compris) — jusqu'ici absente à tous les niveaux
/// (Validator, Handler, entité Domain), ce qui permettait d'accumuler des doublons.</summary>
public sealed class CreerTypeFraisHandler : IRequestHandler<CreerTypeFraisCommand, Guid>
{
    private readonly ITypeFraisRepository _typesFrais;
    private readonly IUnitOfWork _uow;

    public CreerTypeFraisHandler(ITypeFraisRepository typesFrais, IUnitOfWork uow)
    {
        _typesFrais = typesFrais;
        _uow = uow;
    }

    public async Task<Guid> Handle(CreerTypeFraisCommand request, CancellationToken ct)
    {
        var existants = await _typesFrais.ObtenirTousAsync(request.EtablissementId, ct);
        var nomNormalise = NormaliserNom(request.Nom);
        if (existants.Any(t => !t.EstSupprime && NormaliserNom(t.Nom) == nomNormalise))
            throw new ErreurValidationException([$"Un type de frais nommé « {request.Nom.Trim()} » existe déjà."]);

        var typeFrais = new TypeFrais(request.Nom, request.Code, request.Obligatoire, request.Recurrent, request.MontantDefaut, request.Systeme, request.EtablissementId);

        _typesFrais.Ajouter(typeFrais);
        await _uow.EnregistrerAsync(ct);

        return typeFrais.Id;
    }

    private static string NormaliserNom(string nom) => string.Join(' ', nom.Split(' ', StringSplitOptions.RemoveEmptyEntries)).ToUpperInvariant();
}
