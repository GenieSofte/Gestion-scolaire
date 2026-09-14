namespace GenieSoft.Application.Eleves.Queries.ObtenirHistoriqueStatutEleve;

public sealed record HistoriqueStatutEleveDto(Guid Id, Guid EleveId, string AncienStatut, string NouveauStatut, Guid? ChangePar, DateTime DateChangement);
