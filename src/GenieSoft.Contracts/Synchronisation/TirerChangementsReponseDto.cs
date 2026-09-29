namespace GenieSoft.Contracts.Synchronisation;

public sealed record TirerChangementsReponseDto(
    IReadOnlyList<ChangementEntrantDto> Changements,
    long NouveauCurseur,
    bool PlusDeChangements);
