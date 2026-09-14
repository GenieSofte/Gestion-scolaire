namespace GenieSoft.Application.TypesSanction.Queries.ObtenirTypesSanction;

public sealed record TypeSanctionDto(Guid Id, string Code, string Libelle, bool Systeme, Guid? EtablissementId);
