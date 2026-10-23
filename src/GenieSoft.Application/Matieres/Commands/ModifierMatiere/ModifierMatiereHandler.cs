using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Matieres.Commands.ModifierMatiere;

public sealed class ModifierMatiereHandler : IRequestHandler<ModifierMatiereCommand, Unit>
{
    private readonly IMatiereRepository _matieres;
    private readonly IDateTimeProvider _horloge;
    private readonly IUnitOfWork _uow;

    public ModifierMatiereHandler(IMatiereRepository matieres, IDateTimeProvider horloge, IUnitOfWork uow)
    {
        _matieres = matieres;
        _horloge = horloge;
        _uow = uow;
    }

    public async Task<Unit> Handle(ModifierMatiereCommand request, CancellationToken ct)
    {
        var matiere = await _matieres.ObtenirParIdAsync(request.MatiereId, request.EtablissementId, ct);
        if (matiere is null)
            throw new RessourceReferenceeIntrouvableException("matiere");

        matiere.Modifier(request.Nom, request.Code, _horloge.Maintenant);
        if (request.Presentation is { } presentation)
            matiere.DefinirPresentationBulletin(presentation.Ordre, presentation.Groupe, presentation.Nature, _horloge.Maintenant);
        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
