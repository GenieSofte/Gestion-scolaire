using MediatR;

namespace GenieSoft.Application.Enseignants.Queries.ObtenirDocumentsEnseignant;

public sealed record ObtenirDocumentsEnseignantQuery(Guid EtablissementId, Guid EnseignantId) : IRequest<IReadOnlyList<DocumentEnseignantDto>>;
