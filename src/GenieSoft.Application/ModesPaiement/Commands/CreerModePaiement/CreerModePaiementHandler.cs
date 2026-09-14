using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.ModesPaiement.Commands.CreerModePaiement;

public sealed class CreerModePaiementHandler : IRequestHandler<CreerModePaiementCommand, Guid>
{
    private readonly IModePaiementRepository _modesPaiement;
    private readonly IUnitOfWork _uow;

    public CreerModePaiementHandler(IModePaiementRepository modesPaiement, IUnitOfWork uow)
    {
        _modesPaiement = modesPaiement;
        _uow = uow;
    }

    public async Task<Guid> Handle(CreerModePaiementCommand request, CancellationToken ct)
    {
        var modePaiement = new ModePaiement(request.Code, request.Libelle, request.Systeme, request.EtablissementId);

        _modesPaiement.Ajouter(modePaiement);
        await _uow.EnregistrerAsync(ct);

        return modePaiement.Id;
    }
}
