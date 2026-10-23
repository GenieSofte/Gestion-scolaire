using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.TypesEvaluation.Commands.CreerTypeEvaluation;

public sealed class CreerTypeEvaluationHandler : IRequestHandler<CreerTypeEvaluationCommand, Guid>
{
    private readonly ITypeEvaluationRepository _typesEvaluation;
    private readonly IUnitOfWork _uow;

    public CreerTypeEvaluationHandler(ITypeEvaluationRepository typesEvaluation, IUnitOfWork uow)
    {
        _typesEvaluation = typesEvaluation;
        _uow = uow;
    }

    public async Task<Guid> Handle(CreerTypeEvaluationCommand request, CancellationToken ct)
    {
        var type = new TypeEvaluation(request.Code, request.Libelle, request.Systeme, request.EtablissementId, request.Categorie);

        _typesEvaluation.Ajouter(type);
        await _uow.EnregistrerAsync(ct);

        return type.Id;
    }
}
