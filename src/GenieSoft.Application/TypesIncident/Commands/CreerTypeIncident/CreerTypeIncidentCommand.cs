using MediatR;

namespace GenieSoft.Application.TypesIncident.Commands.CreerTypeIncident;

public sealed record CreerTypeIncidentCommand(string Code, string Libelle, bool Systeme, Guid? EtablissementId) : IRequest<Guid>;
