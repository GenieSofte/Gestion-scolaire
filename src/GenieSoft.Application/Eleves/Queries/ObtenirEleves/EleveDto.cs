namespace GenieSoft.Application.Eleves.Queries.ObtenirEleves;

/// <summary>Sexe et DateNaissance sont capturés dès la création de l'élève
/// (voir CreerEleveHandler) mais n'étaient jusqu'ici jamais restitués par
/// cette lecture — même famille de correction que les autres "champs
/// capturés mais jamais restitués" déjà traités dans ce projet, pas une
/// nouvelle fonctionnalité (2026-09-20, débloque Statistiques).</summary>
public sealed record EleveDto(
    Guid Id, string? NumeroMatricule, string Prenom, string Nom, Guid StatutEleveId, bool Actif,
    string? Sexe = null, DateTime? DateNaissance = null);
