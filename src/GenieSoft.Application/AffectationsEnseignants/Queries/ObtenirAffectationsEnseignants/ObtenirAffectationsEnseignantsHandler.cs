using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.AffectationsEnseignants.Queries.ObtenirAffectationsEnseignants;

public sealed class ObtenirAffectationsEnseignantsHandler : IRequestHandler<ObtenirAffectationsEnseignantsQuery, IReadOnlyList<AffectationEnseignantDto>>
{
    private readonly IAffectationEnseignantRepository _affectations;

    public ObtenirAffectationsEnseignantsHandler(IAffectationEnseignantRepository affectations) => _affectations = affectations;

    public async Task<IReadOnlyList<AffectationEnseignantDto>> Handle(ObtenirAffectationsEnseignantsQuery request, CancellationToken ct)
    {
        var affectations = await _affectations.ObtenirToutesAsync(request.EtablissementId, ct);
        return affectations
            .Select(a => new AffectationEnseignantDto(
                a.Id, a.EnseignantId, a.ClasseId, a.MatiereId, a.AnneeScolaireId,
                a.Coefficient, a.HeuresParSemaine, a.ProfesseurPrincipal))
            .ToList();
    }
}
