namespace GenieSoft.Application.TypesFrais.Queries.ObtenirTypesFrais;

public sealed record TypeFraisDto(
    Guid Id, string Nom, string? Code, bool Obligatoire, bool Recurrent, decimal? MontantDefaut, bool Systeme, Guid? EtablissementId,
    bool EstArchive = false);
