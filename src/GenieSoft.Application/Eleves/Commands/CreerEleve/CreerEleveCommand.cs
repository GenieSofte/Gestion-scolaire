using MediatR;

namespace GenieSoft.Application.Eleves.Commands.CreerEleve;

public sealed record CreerEleveCommand(
    Guid EtablissementId,
    string? NumeroMatricule,
    string Prenom,
    string Nom,
    DateTime DateNaissance,
    Guid StatutEleveId,
    string? Sexe,
    string? LieuNaissance = null,
    string? EtablissementPrecedent = null,
    string? PhotoNomFichier = null,
    string? Adresse = null) : IRequest<Guid>;
