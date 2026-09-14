using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.TypesIncident.Commands.CreerTypeIncident;

public sealed class CreerTypeIncidentHandler : IRequestHandler<CreerTypeIncidentCommand, Guid>
{
    private readonly ITypeIncidentRepository _types;
    private readonly IUnitOfWork _uow;

    public CreerTypeIncidentHandler(ITypeIncidentRepository types, IUnitOfWork uow)
    {
        _types = types;
        _uow = uow;
    }

    public async Task<Guid> Handle(CreerTypeIncidentCommand request, CancellationToken ct)
    {
        var type = new TypeIncident(request.Code, request.Libelle, request.Systeme, request.EtablissementId);

        _types.Ajouter(type);
        await _uow.EnregistrerAsync(ct);

        return type.Id;
    }
}
