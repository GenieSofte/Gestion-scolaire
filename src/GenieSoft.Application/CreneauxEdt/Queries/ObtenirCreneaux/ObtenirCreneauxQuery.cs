using MediatR;

namespace GenieSoft.Application.CreneauxEdt.Queries.ObtenirCreneaux;

public sealed record ObtenirCreneauxQuery(Guid EtablissementId, Guid? ClasseId, Guid? EnseignantId, Guid? AnneeScolaireId)
    : IRequest<IReadOnlyList<CreneauEdtDto>>;
