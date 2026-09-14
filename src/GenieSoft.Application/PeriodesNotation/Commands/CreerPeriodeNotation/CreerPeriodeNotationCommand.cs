using MediatR;

namespace GenieSoft.Application.PeriodesNotation.Commands.CreerPeriodeNotation;

public sealed record CreerPeriodeNotationCommand(Guid EtablissementId, Guid AnneeScolaireId, string Nom, DateTime DateDebut, DateTime DateFin)
    : IRequest<Guid>;
