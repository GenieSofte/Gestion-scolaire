using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.StatutsEleves.Commands.CreerStatutEleve;

public sealed class CreerStatutEleveHandler : IRequestHandler<CreerStatutEleveCommand, Guid>
{
    private readonly IStatutEleveRepository _statutsEleves;
    private readonly IUnitOfWork _uow;

    public CreerStatutEleveHandler(IStatutEleveRepository statutsEleves, IUnitOfWork uow)
    {
        _statutsEleves = statutsEleves;
        _uow = uow;
    }

    public async Task<Guid> Handle(CreerStatutEleveCommand request, CancellationToken ct)
    {
        var statut = new StatutEleve(request.Code, request.Libelle, request.Systeme, request.EtablissementId, request.CompteCommeActif);

        _statutsEleves.Ajouter(statut);
        await _uow.EnregistrerAsync(ct);

        return statut.Id;
    }
}
