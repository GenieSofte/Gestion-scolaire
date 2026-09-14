using MediatR;

namespace GenieSoft.Application.AffectationsEnseignants.Commands.CreerAffectationEnseignant;

public sealed record CreerAffectationEnseignantCommand(
    Guid EtablissementId,
    Guid EnseignantId,
    Guid ClasseId,
    Guid MatiereId,
    Guid AnneeScolaireId,
    decimal? Coefficient,
    decimal? HeuresParSemaine,
    bool ProfesseurPrincipal) : IRequest<Guid>;
