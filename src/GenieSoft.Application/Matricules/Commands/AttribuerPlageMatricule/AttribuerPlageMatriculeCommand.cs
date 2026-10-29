using MediatR;

namespace GenieSoft.Application.Matricules.Commands.AttribuerPlageMatricule;

/// <summary>Réserve au poste <paramref name="AppareilId"/> la plage suivante du compteur <paramref name="Cle"/> (RAPPORT.md §139). Idempotente
/// par <paramref name="DemandeId"/> (§141) : la même demande renvoyée reçoit la même plage.</summary>
public sealed record AttribuerPlageMatriculeCommand(Guid EtablissementId, Guid AppareilId, string Cle, Guid DemandeId) : IRequest<PlageMatriculeDto>;

/// <summary>Numéros <paramref name="Debut"/> à <paramref name="Fin"/> inclus, réservés au poste.</summary>
public sealed record PlageMatriculeDto(string Cle, long Debut, long Fin);
