namespace GenieSoft.Application.TypesIncident.Queries.ObtenirTypesIncident;

public sealed record TypeIncidentDto(Guid Id, string Code, string Libelle, bool Systeme, Guid? EtablissementId);
