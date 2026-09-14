namespace GenieSoft.Application.MotifsAbsence.Queries.ObtenirMotifsAbsence;

public sealed record MotifAbsenceDto(Guid Id, string Code, string Libelle, bool Systeme, Guid? EtablissementId);
