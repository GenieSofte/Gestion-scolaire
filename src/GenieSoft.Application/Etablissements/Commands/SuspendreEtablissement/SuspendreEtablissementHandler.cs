using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Etablissements.Commands.SuspendreEtablissement;

public sealed class SuspendreEtablissementHandler : IRequestHandler<SuspendreEtablissementCommand, Unit>
{
    private readonly IEtablissementRepository _etablissements;
    private readonly IUnitOfWork _uow;

    public SuspendreEtablissementHandler(IEtablissementRepository etablissements, IUnitOfWork uow)
    {
        _etablissements = etablissements;
        _uow = uow;
    }

    public async Task<Unit> Handle(SuspendreEtablissementCommand request, CancellationToken ct)
    {
        var etablissement = await _etablissements.ObtenirParIdAsync(request.EtablissementId, ct)
            ?? throw new RessourceReferenceeIntrouvableException("etablissement");

        etablissement.Suspendre(request.Motif, DateTime.UtcNow);
        await _uow.EnregistrerAsync(ct);
        return Unit.Value;
    }
}
