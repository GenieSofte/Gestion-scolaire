using GenieSoft.Domain.Enums;

namespace GenieSoft.Application.Classes.Queries.ObtenirClasses;

public sealed record ClasseDto(
    Guid Id,
    string Nom,
    Guid NiveauClasseId,
    Guid? FiliereId,
    Guid AnneeScolaireId,
    int? Capacite,
    Cycle Cycle,
    TypeEnseignement TypeEnseignement,
    string? Salle,
    bool EstSupprime);
