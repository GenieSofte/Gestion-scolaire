using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.PeriodesNotation.Commands.CreerPeriodeNotation;

public sealed class CreerPeriodeNotationHandler : IRequestHandler<CreerPeriodeNotationCommand, Guid>
{
    private readonly IPeriodeNotationRepository _periodes;
    private readonly IAnneeScolaireRepository _anneesScolaires;
    private readonly IUnitOfWork _uow;

    public CreerPeriodeNotationHandler(IPeriodeNotationRepository periodes, IAnneeScolaireRepository anneesScolaires, IUnitOfWork uow)
    {
        _periodes = periodes;
        _anneesScolaires = anneesScolaires;
        _uow = uow;
    }

    public async Task<Guid> Handle(CreerPeriodeNotationCommand request, CancellationToken ct)
    {
        var anneeScolaire = await _anneesScolaires.ObtenirParIdAsync(request.AnneeScolaireId, request.EtablissementId, ct);
        if (anneeScolaire is null)
            throw new RessourceReferenceeIntrouvableException("année scolaire");

        var periode = new PeriodeNotation(request.EtablissementId, request.AnneeScolaireId, request.Nom, request.DateDebut, request.DateFin);

        _periodes.Ajouter(periode);
        await _uow.EnregistrerAsync(ct);

        return periode.Id;
    }
}
