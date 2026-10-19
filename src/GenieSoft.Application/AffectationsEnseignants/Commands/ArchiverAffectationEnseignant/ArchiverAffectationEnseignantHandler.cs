using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.AffectationsEnseignants.Commands.ArchiverAffectationEnseignant;

/// <summary>Correctif du Point 7.3 de l'audit (PLAN/RECOMMANDATIONS.md, 2026-10-19,
/// bug « changer l'enseignant/la matière d'une classe n'est pas pris en compte ») :
/// jusqu'ici, aucune commande ne permettait de désactiver une affectation —
/// changer de titulaire créait une NOUVELLE affectation sans jamais désactiver
/// l'ancienne, laissant deux affectations ProfesseurPrincipal=true vraies pour la
/// même classe. `ModifierClasseViewModel` appelle désormais cette commande sur
/// l'ancienne affectation avant de créer la nouvelle (voir son commentaire de tête).</summary>
public sealed class ArchiverAffectationEnseignantHandler : IRequestHandler<ArchiverAffectationEnseignantCommand, Unit>
{
    private readonly IAffectationEnseignantRepository _affectations;
    private readonly IDateTimeProvider _horloge;
    private readonly IUnitOfWork _uow;

    public ArchiverAffectationEnseignantHandler(IAffectationEnseignantRepository affectations, IDateTimeProvider horloge, IUnitOfWork uow)
    {
        _affectations = affectations;
        _horloge = horloge;
        _uow = uow;
    }

    public async Task<Unit> Handle(ArchiverAffectationEnseignantCommand request, CancellationToken ct)
    {
        var affectation = await _affectations.ObtenirParIdAsync(request.AffectationEnseignantId, request.EtablissementId, ct);
        if (affectation is null)
            throw new RessourceReferenceeIntrouvableException("affectation d'enseignant");

        affectation.MarquerSupprime(null, _horloge.Maintenant);
        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
