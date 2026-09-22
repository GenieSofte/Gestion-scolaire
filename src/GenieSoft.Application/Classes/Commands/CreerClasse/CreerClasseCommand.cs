using GenieSoft.Domain.Enums;
using MediatR;

namespace GenieSoft.Application.Classes.Commands.CreerClasse;

public sealed record CreerClasseCommand(
    Guid EtablissementId,
    string Nom,
    Guid NiveauClasseId,
    Guid AnneeScolaireId,
    Cycle Cycle,
    TypeEnseignement TypeEnseignement,
    Guid? FiliereId,
    int? Capacite,
    string? Salle) : IRequest<Guid>;
