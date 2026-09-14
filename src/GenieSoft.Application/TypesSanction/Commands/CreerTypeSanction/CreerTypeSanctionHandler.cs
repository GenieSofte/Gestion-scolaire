using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.TypesSanction.Commands.CreerTypeSanction;

public sealed class CreerTypeSanctionHandler : IRequestHandler<CreerTypeSanctionCommand, Guid>
{
    private readonly ITypeSanctionRepository _types;
    private readonly IUnitOfWork _uow;

    public CreerTypeSanctionHandler(ITypeSanctionRepository types, IUnitOfWork uow)
    {
        _types = types;
        _uow = uow;
    }

    public async Task<Guid> Handle(CreerTypeSanctionCommand request, CancellationToken ct)
    {
        var type = new TypeSanction(request.Code, request.Libelle, request.Systeme, request.EtablissementId);

        _types.Ajouter(type);
        await _uow.EnregistrerAsync(ct);

        return type.Id;
    }
}
