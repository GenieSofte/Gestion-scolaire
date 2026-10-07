using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.PeriodesFrais.Commands.CreerPeriodeFrais;

/// <summary>Audit équipe pluridisciplinaire dédié à la modale "Assigner des frais" (RAPPORT.md) :
/// vérifie désormais l'unicité du libellé (insensible à la casse/espaces), même raisonnement
/// qu'<see cref="GenieSoft.Application.TypesFrais.Commands.CreerTypeFrais.CreerTypeFraisHandler"/>.</summary>
public sealed class CreerPeriodeFraisHandler : IRequestHandler<CreerPeriodeFraisCommand, Guid>
{
    private readonly IPeriodeFraisRepository _periodesFrais;
    private readonly IUnitOfWork _uow;

    public CreerPeriodeFraisHandler(IPeriodeFraisRepository periodesFrais, IUnitOfWork uow)
    {
        _periodesFrais = periodesFrais;
        _uow = uow;
    }

    public async Task<Guid> Handle(CreerPeriodeFraisCommand request, CancellationToken ct)
    {
        var existantes = await _periodesFrais.ObtenirTousAsync(request.EtablissementId, ct);
        var libelleNormalise = NormaliserLibelle(request.Libelle);
        if (existantes.Any(p => !p.EstSupprime && NormaliserLibelle(p.Libelle) == libelleNormalise))
            throw new ErreurValidationException([$"Une période de frais nommée « {request.Libelle.Trim()} » existe déjà."]);

        var periodeFrais = new PeriodeFrais(request.Code, request.Libelle, request.Systeme, request.EtablissementId);

        _periodesFrais.Ajouter(periodeFrais);
        await _uow.EnregistrerAsync(ct);

        return periodeFrais.Id;
    }

    private static string NormaliserLibelle(string libelle) => string.Join(' ', libelle.Split(' ', StringSplitOptions.RemoveEmptyEntries)).ToUpperInvariant();
}
