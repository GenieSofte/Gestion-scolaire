using GenieSoft.Domain.Enums;

namespace GenieSoft.Application.SessionsExamen.Queries.ObtenirSessionsExamen;

public sealed record SessionExamenDto(Guid Id, TypeExamen Type, Guid AnneeScolaireId, EtapeSessionExamen Etape);
