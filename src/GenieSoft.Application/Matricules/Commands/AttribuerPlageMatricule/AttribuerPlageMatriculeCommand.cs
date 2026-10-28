using MediatR;

namespace GenieSoft.Application.Matricules.Commands.AttribuerPlageMatricule;

/// <summary>Réserve au poste <paramref name="AppareilId"/> la plage suivante du compteur <paramref name="Cle"/> (RAPPORT.md §139).</summary>
public sealed record AttribuerPlageMatriculeCommand(Guid EtablissementId, Guid AppareilId, string Cle) : IRequest<PlageMatriculeDto>;

/// <summary>Numéros <paramref name="Debut"/> à <paramref name="Fin"/> inclus, réservés au poste.</summary>
public sealed record PlageMatriculeDto(string Cle, long Debut, long Fin);
