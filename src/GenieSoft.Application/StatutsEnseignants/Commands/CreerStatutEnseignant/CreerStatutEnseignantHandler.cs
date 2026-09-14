using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.StatutsEnseignants.Commands.CreerStatutEnseignant;

public sealed class CreerStatutEnseignantHandler : IRequestHandler<CreerStatutEnseignantCommand, Guid>
{
    private readonly IStatutEnseignantRepository _statutsEnseignants;
    private readonly IUnitOfWork _uow;

    public CreerStatutEnseignantHandler(IStatutEnseignantRepository statutsEnseignants, IUnitOfWork uow)
    {
        _statutsEnseignants = statutsEnseignants;
        _uow = uow;
    }

    public async Task<Guid> Handle(CreerStatutEnseignantCommand request, CancellationToken ct)
    {
        var statut = new StatutEnseignant(request.Code, request.Libelle, request.Systeme, request.EtablissementId);

        _statutsEnseignants.Ajouter(statut);
        await _uow.EnregistrerAsync(ct);

        return statut.Id;
    }
}
