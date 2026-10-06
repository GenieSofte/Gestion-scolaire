using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.NiveauxClasses.Commands.ModifierNiveauClasse;

public sealed class ModifierNiveauClasseHandler : IRequestHandler<ModifierNiveauClasseCommand, Unit>
{
    private readonly INiveauClasseRepository _niveauxClasses;
    private readonly IDateTimeProvider _horloge;
    private readonly IUnitOfWork _uow;

    public ModifierNiveauClasseHandler(INiveauClasseRepository niveauxClasses, IDateTimeProvider horloge, IUnitOfWork uow)
    {
        _niveauxClasses = niveauxClasses;
        _horloge = horloge;
        _uow = uow;
    }

    public async Task<Unit> Handle(ModifierNiveauClasseCommand request, CancellationToken ct)
    {
        var niveauClasse = await _niveauxClasses.ObtenirParIdAsync(request.NiveauClasseId, request.EtablissementId, ct);
        if (niveauClasse is null)
            throw new RessourceReferenceeIntrouvableException("niveau_classe");

        niveauClasse.Modifier(request.Nom, request.TypeExamenAssocie, _horloge.Maintenant);
        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
