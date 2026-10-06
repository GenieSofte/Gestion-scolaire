using GenieSoft.Domain.Enums;

namespace GenieSoft.Application.Presences.Queries.ObtenirHistoriquePresence;

public sealed record HistoriquePresenceDto(
    Guid Id,
    Guid PresenceId,
    TypeActionHistoriquePresence TypeAction,
    StatutPresence? AncienStatut,
    StatutPresence? NouveauStatut,
    Guid? AncienMotifAbsenceId,
    Guid? NouveauMotifAbsenceId,
    StatutJustification? AncienneJustification,
    StatutJustification? NouvelleJustification,
    Guid? ModifiePar,
    DateTime DateAction);
