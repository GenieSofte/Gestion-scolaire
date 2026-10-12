using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Echeanciers.Commands.ModifierEcheancier;

public sealed class ModifierEcheancierHandler : IRequestHandler<ModifierEcheancierCommand, Unit>
{
    private readonly IEcheancierRepository _echeanciers;
    private readonly IDateTimeProvider _horloge;
    private readonly IUnitOfWork _uow;

    public ModifierEcheancierHandler(IEcheancierRepository echeanciers, IDateTimeProvider horloge, IUnitOfWork uow)
    {
        _echeanciers = echeanciers;
        _horloge = horloge;
        _uow = uow;
    }

    public async Task<Unit> Handle(ModifierEcheancierCommand request, CancellationToken ct)
    {
        var echeancier = await _echeanciers.ObtenirParIdAsync(request.EcheancierId, request.EtablissementId, ct);
        if (echeancier is null)
            throw new RessourceReferenceeIntrouvableException("échéancier");

        echeancier.Modifier(request.MontantTotal, request.Echeance, request.MontantReduction, request.MotifReduction, _horloge.Maintenant);
        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
