using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Evaluations.Queries.ObtenirEvaluations;

public sealed class ObtenirEvaluationsHandler : IRequestHandler<ObtenirEvaluationsQuery, IReadOnlyList<EvaluationDto>>
{
    private readonly IEvaluationRepository _evaluations;

    public ObtenirEvaluationsHandler(IEvaluationRepository evaluations) => _evaluations = evaluations;

    public async Task<IReadOnlyList<EvaluationDto>> Handle(ObtenirEvaluationsQuery request, CancellationToken ct)
    {
        var evaluations = await _evaluations.ObtenirToutesAsync(request.EtablissementId, ct);
        return evaluations
            .Select(e => new EvaluationDto(
                e.Id, e.PeriodeId, e.ClasseId, e.MatiereId, e.EnseignantId, e.TypeEvaluationId,
                e.Nom, e.DateEvaluation, e.NoteMaximale, e.Coefficient, e.Statut, e.Annulee, e.MotifAnnulation))
            .ToList();
    }
}
