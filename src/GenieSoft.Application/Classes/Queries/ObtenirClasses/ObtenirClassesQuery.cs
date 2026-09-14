using MediatR;

namespace GenieSoft.Application.Classes.Queries.ObtenirClasses;

public sealed record ObtenirClassesQuery(Guid EtablissementId) : IRequest<IReadOnlyList<ClasseDto>>;
