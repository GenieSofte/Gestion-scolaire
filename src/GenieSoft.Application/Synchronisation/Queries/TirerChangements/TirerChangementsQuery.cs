using GenieSoft.Contracts.Synchronisation;
using MediatR;

namespace GenieSoft.Application.Synchronisation.Queries.TirerChangements;

/// <summary><paramref name="Permissions"/> et <paramref name="UtilisateurId"/> (RAPPORT.md §144) : celles du compte qui synchronise. Une table
/// sensible ne descend que vers un compte qui a le droit de la lire. Null : aucun filtrage (appel interne ou test).</summary>
public sealed record TirerChangementsQuery(Guid EtablissementId, long Curseur, IReadOnlyList<string>? Permissions = null, Guid? UtilisateurId = null)
    : IRequest<TirerChangementsReponseDto>;
