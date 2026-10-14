using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Etablissements.Commands.ReactiverEtablissement;

public sealed class ReactiverEtablissementHandler : IRequestHandler<ReactiverEtablissementCommand, Unit>
{
    private readonly IEtablissementRepository _etablissements;
    private readonly IUnitOfWork _uow;

    public ReactiverEtablissementHandler(IEtablissementRepository etablissements, IUnitOfWork uow)
    {
        _etablissements = etablissements;
        _uow = uow;
    }

    public async Task<Unit> Handle(ReactiverEtablissementCommand request, CancellationToken ct)
    {
        var etablissement = await _etablissements.ObtenirParIdAsync(request.EtablissementId, ct)
            ?? throw new RessourceReferenceeIntrouvableException("etablissement");

        etablissement.Reactiver(DateTime.UtcNow);
        await _uow.EnregistrerAsync(ct);
        return Unit.Value;
    }
}
