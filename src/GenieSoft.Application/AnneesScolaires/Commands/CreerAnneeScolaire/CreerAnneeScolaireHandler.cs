using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.AnneesScolaires.Commands.CreerAnneeScolaire;

public sealed class CreerAnneeScolaireHandler : IRequestHandler<CreerAnneeScolaireCommand, Guid>
{
    private readonly IAnneeScolaireRepository _anneesScolaires;
    private readonly IUnitOfWork _uow;

    public CreerAnneeScolaireHandler(IAnneeScolaireRepository anneesScolaires, IUnitOfWork uow)
    {
        _anneesScolaires = anneesScolaires;
        _uow = uow;
    }

    public async Task<Guid> Handle(CreerAnneeScolaireCommand request, CancellationToken ct)
    {
        var anneeScolaire = new AnneeScolaire(request.EtablissementId, request.Libelle, request.DateDebut, request.DateFin);

        _anneesScolaires.Ajouter(anneeScolaire);
        await _uow.EnregistrerAsync(ct);

        return anneeScolaire.Id;
    }
}
