using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Etablissements.Commands.ModifierParametresAcademiquesEtablissement;

public sealed class ModifierParametresAcademiquesEtablissementHandler
    : IRequestHandler<ModifierParametresAcademiquesEtablissementCommand, Unit>
{
    private readonly IEtablissementRepository _etablissements;
    private readonly IDateTimeProvider _horloge;
    private readonly IUnitOfWork _uow;

    public ModifierParametresAcademiquesEtablissementHandler(IEtablissementRepository etablissements, IDateTimeProvider horloge, IUnitOfWork uow)
    {
        _etablissements = etablissements;
        _horloge = horloge;
        _uow = uow;
    }

    public async Task<Unit> Handle(ModifierParametresAcademiquesEtablissementCommand request, CancellationToken ct)
    {
        var etablissement = await _etablissements.ObtenirParIdAsync(request.EtablissementId, ct);
        if (etablissement is null)
            throw new RessourceReferenceeIntrouvableException("établissement");

        etablissement.ModifierParametresAcademiques(
            request.SeuilMoyennePassage, request.DelaiJustificationAbsenceJours, request.CapaciteMaxClasse,
            request.BlocageBulletinSiImpaye, request.GenerationMatriculeAutomatique, _horloge.Maintenant, request.NoteConduiteParDefaut,
            request.CoefficientConduite);

        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
