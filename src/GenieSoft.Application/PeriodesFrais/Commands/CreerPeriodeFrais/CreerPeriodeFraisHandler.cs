using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.PeriodesFrais.Commands.CreerPeriodeFrais;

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
        var periodeFrais = new PeriodeFrais(request.Code, request.Libelle, request.Systeme, request.EtablissementId);

        _periodesFrais.Ajouter(periodeFrais);
        await _uow.EnregistrerAsync(ct);

        return periodeFrais.Id;
    }
}
