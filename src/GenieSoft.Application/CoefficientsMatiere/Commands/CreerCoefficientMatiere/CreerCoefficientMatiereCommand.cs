using MediatR;

namespace GenieSoft.Application.CoefficientsMatiere.Commands.CreerCoefficientMatiere;

public sealed record CreerCoefficientMatiereCommand(Guid EtablissementId, Guid MatiereId, Guid NiveauClasseId, Guid AnneeScolaireId, decimal Coefficient)
    : IRequest<Guid>;
