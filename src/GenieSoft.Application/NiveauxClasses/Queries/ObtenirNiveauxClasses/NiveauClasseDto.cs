using GenieSoft.Domain.Enums;

namespace GenieSoft.Application.NiveauxClasses.Queries.ObtenirNiveauxClasses;

public sealed record NiveauClasseDto(Guid Id, string Nom, Cycle Cycle, TypeExamen? TypeExamenAssocie);
