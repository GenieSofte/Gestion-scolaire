namespace GenieSoft.Application.ReferentielPays.Queries.ObtenirReferentielPays;

public sealed record PaysDto(
    Guid Id, string Code, string Nom, string IntituleEtat, string? DeviseNationale, string? CouleursDrapeau,
    string MinistereEducation, string? MinistereEnseignementProfessionnel, string? LibelleDirectionRegionale,
    IReadOnlyList<string> Regions, string Devise, string LangueOfficielle, string? OrganismeExamens);
