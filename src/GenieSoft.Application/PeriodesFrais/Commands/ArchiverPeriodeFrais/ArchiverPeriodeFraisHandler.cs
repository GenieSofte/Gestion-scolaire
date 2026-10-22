using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.PeriodesFrais.Commands.ArchiverPeriodeFrais;

/// <summary>Archive (supprime logiquement) une période de frais personnalisée — même raisonnement
/// qu'<see cref="GenieSoft.Application.TypesFrais.Commands.ArchiverTypeFrais.ArchiverTypeFraisHandler"/>.</summary>
public sealed class ArchiverPeriodeFraisHandler : IRequestHandler<ArchiverPeriodeFraisCommand, Unit>
{
    private readonly IPeriodeFraisRepository _periodesFrais;
    private readonly IDateTimeProvider _horloge;
    private readonly IUnitOfWork _uow;

    public ArchiverPeriodeFraisHandler(IPeriodeFraisRepository periodesFrais, IDateTimeProvider horloge, IUnitOfWork uow)
    {
        _periodesFrais = periodesFrais;
        _horloge = horloge;
        _uow = uow;
    }

    public async Task<Unit> Handle(ArchiverPeriodeFraisCommand request, CancellationToken ct)
    {
        var periodeFrais = await _periodesFrais.ObtenirParIdAsync(request.PeriodeFraisId, ct);
        if (periodeFrais is null || (!periodeFrais.Systeme && periodeFrais.EtablissementId != request.EtablissementId))
            throw new RessourceReferenceeIntrouvableException("période de frais");

        if (periodeFrais.Systeme)
            throw new ErreurValidationException([$"« {periodeFrais.Libelle} » est une période de frais fournie par GénieSchool et ne peut pas être archivée."]);

        periodeFrais.MarquerSupprime(request.UtilisateurId, _horloge.Maintenant);
        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
