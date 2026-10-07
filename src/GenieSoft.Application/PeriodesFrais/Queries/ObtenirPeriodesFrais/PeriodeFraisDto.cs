namespace GenieSoft.Application.PeriodesFrais.Queries.ObtenirPeriodesFrais;

public sealed record PeriodeFraisDto(Guid Id, string Code, string Libelle, bool Systeme, Guid? EtablissementId, bool EstArchive = false);
