using GenieSoft.Domain.Enums;
using MediatR;

namespace GenieSoft.Application.TypesEvaluation.Commands.CreerTypeEvaluation;

public sealed record CreerTypeEvaluationCommand(
    string Code, string Libelle, bool Systeme, Guid? EtablissementId, CategorieEvaluation Categorie = CategorieEvaluation.Autre)
    : IRequest<Guid>;
