namespace GenieSoft.Application.Tuteurs.Queries.ObtenirTuteurs;

public sealed record TuteurDto(
    Guid Id, string Prenom, string Nom, string? LienParente, string TelephonePrincipal, string? TelephoneSecondaire, bool EstPayeur);
