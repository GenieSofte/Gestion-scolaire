namespace GenieSoft.Application.Enseignants.Queries.ObtenirEnseignants;

public sealed record EnseignantDto(
    Guid Id, string Prenom, string Nom, Guid StatutEnseignantId, bool Actif,
    string? CodeEnseignant, string? Sexe, string? Telephone, string? Qualification, string? Specialite,
    string? Email, IReadOnlyList<Guid> MatiereIds, string? NumeroCarteIdentite = null, int? AnneesExperience = null);
