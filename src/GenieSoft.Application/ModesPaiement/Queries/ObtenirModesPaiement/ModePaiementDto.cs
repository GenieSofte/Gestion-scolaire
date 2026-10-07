namespace GenieSoft.Application.ModesPaiement.Queries.ObtenirModesPaiement;

public sealed record ModePaiementDto(Guid Id, string Code, string Libelle, bool Systeme, Guid? EtablissementId, bool EstArchive = false);
