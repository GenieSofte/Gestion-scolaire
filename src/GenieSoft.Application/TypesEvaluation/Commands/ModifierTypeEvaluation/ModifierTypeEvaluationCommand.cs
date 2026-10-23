using GenieSoft.Domain.Enums;
using MediatR;

namespace GenieSoft.Application.TypesEvaluation.Commands.ModifierTypeEvaluation;

/// <param name="Categorie">Null : la catégorie ne change pas.</param>
public sealed record ModifierTypeEvaluationCommand(
    Guid EtablissementId, Guid TypeEvaluationId, string Code, string Libelle, CategorieEvaluation? Categorie = null) : IRequest<Unit>;
