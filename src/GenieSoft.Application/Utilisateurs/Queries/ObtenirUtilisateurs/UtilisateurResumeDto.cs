namespace GenieSoft.Application.Utilisateurs.Queries.ObtenirUtilisateurs;

/// <summary>
/// Depuis le 2026-10-06 (RAPPORT.md §62), expose aussi Telephone/Email/
/// DerniereConnexion/TentativesEchec/VerrouilleJusquA : la fiche utilisateur
/// affichait auparavant ces données en texte XAML codé en dur, alors qu'elles
/// existent réellement dans l'entité Utilisateur côté serveur.
/// </summary>
public sealed record UtilisateurResumeDto(
    Guid Id, string NomUtilisateur, string NomComplet, bool Actif,
    string? Telephone, string? Email, DateTime? DerniereConnexion, int TentativesEchec, DateTime? VerrouilleJusquA);
