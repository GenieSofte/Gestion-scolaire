using MediatR;

namespace GenieSoft.Application.Eleves.Commands.ModifierEleve;

public sealed record ModifierEleveCommand(
    Guid EtablissementId,
    Guid EleveId,
    string Prenom,
    string Nom,
    DateTime DateNaissance,
    string? Sexe,
    string? LieuNaissance = null,
    string? EtablissementPrecedent = null,
    string? PhotoNomFichier = null,
    string? Adresse = null) : IRequest<Unit>;
