namespace GenieSoft.Application.HistoriqueScolaire.Queries.ObtenirHistoriqueScolaire;

public sealed record HistoriqueScolaireDto(
    Guid Id, Guid EleveId, string AnneeScolaire, string NomEtablissement, string NiveauClasse,
    decimal? MoyenneGenerale, int? Rang, string? Decision);
