using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Classes.Commands.ModifierClasse;

public sealed class ModifierClasseHandler : IRequestHandler<ModifierClasseCommand, Unit>
{
    private readonly IClasseRepository _classes;
    private readonly IDateTimeProvider _horloge;
    private readonly IUnitOfWork _uow;

    public ModifierClasseHandler(IClasseRepository classes, IDateTimeProvider horloge, IUnitOfWork uow)
    {
        _classes = classes;
        _horloge = horloge;
        _uow = uow;
    }

    public async Task<Unit> Handle(ModifierClasseCommand request, CancellationToken ct)
    {
        var classe = await _classes.ObtenirParIdAsync(request.ClasseId, request.EtablissementId, ct);
        if (classe is null)
            throw new RessourceReferenceeIntrouvableException("classe");

        classe.Modifier(request.Nom, request.Cycle, request.Capacite, request.Salle, _horloge.Maintenant);
        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
