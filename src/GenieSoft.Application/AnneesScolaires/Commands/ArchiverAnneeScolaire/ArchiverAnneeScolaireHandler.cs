using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.AnneesScolaires.Commands.ArchiverAnneeScolaire;

public sealed class ArchiverAnneeScolaireHandler : IRequestHandler<ArchiverAnneeScolaireCommand, Unit>
{
    private readonly IAnneeScolaireRepository _anneesScolaires;
    private readonly IDateTimeProvider _horloge;
    private readonly IUnitOfWork _uow;

    public ArchiverAnneeScolaireHandler(IAnneeScolaireRepository anneesScolaires, IDateTimeProvider horloge, IUnitOfWork uow)
    {
        _anneesScolaires = anneesScolaires;
        _horloge = horloge;
        _uow = uow;
    }

    public async Task<Unit> Handle(ArchiverAnneeScolaireCommand request, CancellationToken ct)
    {
        var anneeScolaire = await _anneesScolaires.ObtenirParIdAsync(request.AnneeScolaireId, request.EtablissementId, ct);
        if (anneeScolaire is null)
            throw new RessourceReferenceeIntrouvableException("annee_scolaire");

        anneeScolaire.MarquerSupprime(request.UtilisateurId, _horloge.Maintenant);
        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
