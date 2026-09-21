using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.AnneesScolaires.Commands.ModifierAnneeScolaire;

public sealed class ModifierAnneeScolaireHandler : IRequestHandler<ModifierAnneeScolaireCommand, Unit>
{
    private readonly IAnneeScolaireRepository _anneesScolaires;
    private readonly IDateTimeProvider _horloge;
    private readonly IUnitOfWork _uow;

    public ModifierAnneeScolaireHandler(IAnneeScolaireRepository anneesScolaires, IDateTimeProvider horloge, IUnitOfWork uow)
    {
        _anneesScolaires = anneesScolaires;
        _horloge = horloge;
        _uow = uow;
    }

    public async Task<Unit> Handle(ModifierAnneeScolaireCommand request, CancellationToken ct)
    {
        var anneeScolaire = await _anneesScolaires.ObtenirParIdAsync(request.AnneeScolaireId, request.EtablissementId, ct);
        if (anneeScolaire is null)
            throw new RessourceReferenceeIntrouvableException("annee_scolaire");

        anneeScolaire.Modifier(request.Libelle, request.DateDebut, request.DateFin, _horloge.Maintenant);
        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
