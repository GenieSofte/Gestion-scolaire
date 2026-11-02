using MediatR;

namespace GenieSoft.Application.Enseignants.Commands.CreerEnseignant;

public sealed record CreerEnseignantCommand(
    Guid EtablissementId,
    string Prenom,
    string Nom,
    Guid StatutEnseignantId,
    string? CodeEnseignant,
    string? Sexe,
    string? Telephone,
    string? Qualification,
    string? Specialite,
    string? Email,
    IReadOnlyList<Guid>? MatiereIds,
    string? NumeroCarteIdentite = null,
    int? AnneesExperience = null) : IRequest<Guid>;
