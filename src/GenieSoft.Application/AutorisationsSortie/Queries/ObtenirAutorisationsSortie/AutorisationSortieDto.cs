using GenieSoft.Domain.Enums;

namespace GenieSoft.Application.AutorisationsSortie.Queries.ObtenirAutorisationsSortie;

public sealed record AutorisationSortieDto(
    Guid Id, Guid EleveId, DateTime Date, TimeSpan? HeureDebut, TimeSpan? HeureFin, string? Motif,
    string NomPersonneAutorisee, string? TelephonePersonneAutorisee, bool ConsentementParentPapier,
    StatutAutorisationSortie Statut, Guid? EnregistrePar);
