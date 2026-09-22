using MediatR;

namespace GenieSoft.Application.Filieres.Commands.ModifierFiliere;

public sealed record ModifierFiliereCommand(Guid EtablissementId, Guid FiliereId, string Nom) : IRequest<Unit>;
