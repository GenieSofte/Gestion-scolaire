using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.GrillesTarifaires.Commands.ModifierGrilleTarifaire;

public sealed class ModifierGrilleTarifaireHandler : IRequestHandler<ModifierGrilleTarifaireCommand, Unit>
{
    private readonly IGrilleTarifaireRepository _grillesTarifaires;
    private readonly IDateTimeProvider _horloge;
    private readonly IUnitOfWork _uow;

    public ModifierGrilleTarifaireHandler(IGrilleTarifaireRepository grillesTarifaires, IDateTimeProvider horloge, IUnitOfWork uow)
    {
        _grillesTarifaires = grillesTarifaires;
        _horloge = horloge;
        _uow = uow;
    }

    public async Task<Unit> Handle(ModifierGrilleTarifaireCommand request, CancellationToken ct)
    {
        var grilleTarifaire = await _grillesTarifaires.ObtenirParIdAsync(request.GrilleTarifaireId, request.EtablissementId, ct);
        if (grilleTarifaire is null)
            throw new RessourceReferenceeIntrouvableException("grille_tarifaire");

        grilleTarifaire.Modifier(request.Montant, _horloge.Maintenant);
        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
