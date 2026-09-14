using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.TypesFrais.Commands.CreerTypeFrais;

public sealed class CreerTypeFraisHandler : IRequestHandler<CreerTypeFraisCommand, Guid>
{
    private readonly ITypeFraisRepository _typesFrais;
    private readonly IUnitOfWork _uow;

    public CreerTypeFraisHandler(ITypeFraisRepository typesFrais, IUnitOfWork uow)
    {
        _typesFrais = typesFrais;
        _uow = uow;
    }

    public async Task<Guid> Handle(CreerTypeFraisCommand request, CancellationToken ct)
    {
        var typeFrais = new TypeFrais(request.Nom, request.Code, request.Obligatoire, request.Recurrent, request.MontantDefaut, request.Systeme, request.EtablissementId);

        _typesFrais.Ajouter(typeFrais);
        await _uow.EnregistrerAsync(ct);

        return typeFrais.Id;
    }
}
