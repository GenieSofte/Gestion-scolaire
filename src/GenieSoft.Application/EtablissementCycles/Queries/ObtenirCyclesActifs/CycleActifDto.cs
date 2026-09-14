using GenieSoft.Domain.Enums;

namespace GenieSoft.Application.EtablissementCycles.Queries.ObtenirCyclesActifs;

public sealed record CycleActifDto(Guid Id, Cycle Cycle, DateTime? DateActivation);
