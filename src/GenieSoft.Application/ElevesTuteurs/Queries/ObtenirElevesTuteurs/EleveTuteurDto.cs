namespace GenieSoft.Application.ElevesTuteurs.Queries.ObtenirElevesTuteurs;

public sealed record EleveTuteurDto(Guid Id, Guid EleveId, Guid TuteurId, bool ContactUrgence, int? OrdrePriorite);
