using MediatR;

namespace GenieSoft.Application.Eleves.Commands.ModifierEleve;

public sealed record ModifierEleveCommand(
    Guid EtablissementId,
    Guid EleveId,
    string Prenom,
    string Nom,
    DateTime DateNaissance,
    string? Sexe) : IRequest<Unit>;
