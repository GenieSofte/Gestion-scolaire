using MediatR;

namespace GenieSoft.Application.Enseignants.Commands.ModifierEnseignant;

public sealed record ModifierEnseignantCommand(
    Guid EtablissementId,
    Guid EnseignantId,
    string Prenom,
    string Nom,
    Guid StatutEnseignantId,
    string? Sexe,
    string? Telephone,
    string? Qualification,
    string? Specialite,
    string? Email,
    IReadOnlyList<Guid>? MatiereIds,
    string? NumeroCarteIdentite = null,
    int? AnneesExperience = null) : IRequest<Unit>;
