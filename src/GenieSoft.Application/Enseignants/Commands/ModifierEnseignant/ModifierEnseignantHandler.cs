using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Enseignants.Commands.ModifierEnseignant;

public sealed class ModifierEnseignantHandler : IRequestHandler<ModifierEnseignantCommand, Unit>
{
    private readonly IEnseignantRepository _enseignants;
    private readonly IStatutEnseignantRepository _statutsEnseignants;
    private readonly IDateTimeProvider _horloge;
    private readonly IUnitOfWork _uow;

    public ModifierEnseignantHandler(
        IEnseignantRepository enseignants, IStatutEnseignantRepository statutsEnseignants, IDateTimeProvider horloge, IUnitOfWork uow)
    {
        _enseignants = enseignants;
        _statutsEnseignants = statutsEnseignants;
        _horloge = horloge;
        _uow = uow;
    }

    public async Task<Unit> Handle(ModifierEnseignantCommand request, CancellationToken ct)
    {
        var enseignant = await _enseignants.ObtenirParIdAsync(request.EnseignantId, request.EtablissementId, ct);
        if (enseignant is null)
            throw new RessourceReferenceeIntrouvableException("enseignant");

        var statutEnseignant = await _statutsEnseignants.ObtenirParIdAsync(request.StatutEnseignantId, ct);
        if (statutEnseignant is null || (!statutEnseignant.Systeme && statutEnseignant.EtablissementId != request.EtablissementId))
            throw new RessourceReferenceeIntrouvableException("statut enseignant");

        enseignant.Modifier(
            request.Prenom, request.Nom, request.StatutEnseignantId, request.Sexe, request.Telephone,
            request.Qualification, request.Specialite, _horloge.Maintenant);
        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
