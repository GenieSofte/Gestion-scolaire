namespace GenieSoft.Contracts.Synchronisation;

public sealed record PousserChangementsRequeteDto(Guid AppareilId, IReadOnlyList<ChangementEntrantDto> Changements, int VersionProtocole = 1);
