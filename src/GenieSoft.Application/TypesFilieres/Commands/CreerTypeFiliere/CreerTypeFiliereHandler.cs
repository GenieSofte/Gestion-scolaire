using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.TypesFilieres.Commands.CreerTypeFiliere;

public sealed class CreerTypeFiliereHandler : IRequestHandler<CreerTypeFiliereCommand, Guid>
{
    private readonly ITypeFiliereRepository _typesFilieres;
    private readonly IUnitOfWork _uow;

    public CreerTypeFiliereHandler(ITypeFiliereRepository typesFilieres, IUnitOfWork uow)
    {
        _typesFilieres = typesFilieres;
        _uow = uow;
    }

    public async Task<Guid> Handle(CreerTypeFiliereCommand request, CancellationToken ct)
    {
        var typeFiliere = new TypeFiliere(request.Code, request.Nom, request.Systeme, request.EtablissementId);

        _typesFilieres.Ajouter(typeFiliere);
        await _uow.EnregistrerAsync(ct);

        return typeFiliere.Id;
    }
}
