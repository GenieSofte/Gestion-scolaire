namespace GenieSoft.Application.CategoriesDepense.Queries.ObtenirCategoriesDepense;

public sealed record CategorieDepenseDto(Guid Id, string Nom, bool Systeme, Guid? EtablissementId, bool EstArchive = false);
