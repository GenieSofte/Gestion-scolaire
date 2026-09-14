namespace GenieSoft.Application.AffectationsEnseignants.Queries.ObtenirAffectationsEnseignants;

public sealed record AffectationEnseignantDto(
    Guid Id, Guid EnseignantId, Guid ClasseId, Guid MatiereId, Guid AnneeScolaireId,
    decimal? Coefficient, decimal? HeuresParSemaine, bool ProfesseurPrincipal);
