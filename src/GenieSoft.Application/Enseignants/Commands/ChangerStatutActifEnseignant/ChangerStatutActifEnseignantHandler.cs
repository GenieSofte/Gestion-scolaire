using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Enseignants.Commands.ChangerStatutActifEnseignant;

public sealed class ChangerStatutActifEnseignantHandler : IRequestHandler<ChangerStatutActifEnseignantCommand, Unit>
{
    private readonly IEnseignantRepository _enseignants;
    private readonly IDateTimeProvider _horloge;
    private readonly IUnitOfWork _uow;

    public ChangerStatutActifEnseignantHandler(IEnseignantRepository enseignants, IDateTimeProvider horloge, IUnitOfWork uow)
    {
        _enseignants = enseignants;
        _horloge = horloge;
        _uow = uow;
    }

    public async Task<Unit> Handle(ChangerStatutActifEnseignantCommand request, CancellationToken ct)
    {
        var enseignant = await _enseignants.ObtenirParIdAsync(request.EnseignantId, request.EtablissementId, ct);
        if (enseignant is null)
            throw new RessourceReferenceeIntrouvableException("enseignant");

        if (request.Actif)
            enseignant.Activer(_horloge.Maintenant);
        else
            enseignant.Desactiver(_horloge.Maintenant);

        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
