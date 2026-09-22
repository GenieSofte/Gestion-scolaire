using GenieSoft.Domain.Enums;
using MediatR;

namespace GenieSoft.Application.Classes.Commands.ModifierClasse;

public sealed record ModifierClasseCommand(
    Guid EtablissementId,
    Guid ClasseId,
    string Nom,
    Cycle Cycle,
    int? Capacite,
    string? Salle) : IRequest<Unit>;
