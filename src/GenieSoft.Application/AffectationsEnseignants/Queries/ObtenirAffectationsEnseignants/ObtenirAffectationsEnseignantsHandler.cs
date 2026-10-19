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
        // !EstSupprime (Point 7.3 de l'audit, 2026-10-19) : une affectation archivée
        // (ex. ancien titulaire remplacé) ne doit plus apparaître — contrairement à
        // Matière (Point 10.1), aucun consommateur n'a besoin de voir une affectation
        // retirée (ni l'affichage du titulaire courant, ni la génération de bulletins,
        // qui recopie le nom de l'enseignant au moment de la génération).
        return affectations
            .Where(a => !a.EstSupprime)
            .Select(a => new AffectationEnseignantDto(
                a.Id, a.EnseignantId, a.ClasseId, a.MatiereId, a.AnneeScolaireId,
                a.Coefficient, a.HeuresParSemaine, a.ProfesseurPrincipal))
            .ToList();
    }
}
