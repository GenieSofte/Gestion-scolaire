using GenieSoft.Domain.Enums;

namespace GenieSoft.Application.SessionsExamen.Queries.ObtenirCandidatsSession;

public sealed record CandidatExamenDto(Guid Id, Guid EleveId, Guid ClasseId, ResultatExamen Resultat);
