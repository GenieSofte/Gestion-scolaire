namespace GenieSoft.Application.Matieres.Queries.ObtenirMatieres;

using GenieSoft.Domain.Enums;

public sealed record MatiereDto(
    Guid Id, string Nom, string? Code, bool EstSupprime, int OrdreBulletin = 0, string? GroupeBulletin = null,
    NatureMatiere Nature = NatureMatiere.Normale);
