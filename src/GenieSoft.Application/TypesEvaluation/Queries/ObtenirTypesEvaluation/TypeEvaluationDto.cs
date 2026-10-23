namespace GenieSoft.Application.TypesEvaluation.Queries.ObtenirTypesEvaluation;

using GenieSoft.Domain.Enums;

public sealed record TypeEvaluationDto(Guid Id, string Code, string Libelle, bool Systeme, CategorieEvaluation Categorie = CategorieEvaluation.Autre);
