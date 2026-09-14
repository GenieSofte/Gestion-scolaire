using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Matieres.Commands.CreerMatiere;

public sealed class CreerMatiereHandler : IRequestHandler<CreerMatiereCommand, Guid>
{
    private readonly IMatiereRepository _matieres;
    private readonly IUnitOfWork _uow;

    public CreerMatiereHandler(IMatiereRepository matieres, IUnitOfWork uow)
    {
        _matieres = matieres;
        _uow = uow;
    }

    public async Task<Guid> Handle(CreerMatiereCommand request, CancellationToken ct)
    {
        var matiere = new Matiere(request.EtablissementId, request.Nom, request.Code);

        _matieres.Ajouter(matiere);
        await _uow.EnregistrerAsync(ct);

        return matiere.Id;
    }
}
