namespace GenieSoft.Application.CoefficientsMatiere.Queries.ObtenirCoefficientsMatiere;

public sealed record CoefficientMatiereDto(Guid Id, Guid MatiereId, Guid NiveauClasseId, Guid AnneeScolaireId, decimal Coefficient);
