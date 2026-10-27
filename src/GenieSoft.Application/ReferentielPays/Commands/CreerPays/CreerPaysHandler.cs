using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.ReferentielPays.Commands.CreerPays;

public sealed class CreerPaysHandler : IRequestHandler<CreerPaysCommand, Guid>
{
    private readonly IPaysRepository _pays;
    private readonly IUnitOfWork _uow;

    public CreerPaysHandler(IPaysRepository pays, IUnitOfWork uow)
    {
        _pays = pays;
        _uow = uow;
    }

    public async Task<Guid> Handle(CreerPaysCommand request, CancellationToken ct)
    {
        var pays = new Pays(request.Code, request.Fiche);
        if (await _pays.ObtenirParCodeAsync(pays.Code, ct) is not null)
            throw new PaysDejaExistantException(pays.Code);

        _pays.Ajouter(pays);
        await _uow.EnregistrerAsync(ct);
        return pays.Id;
    }
}
