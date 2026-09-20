using MediatR;

namespace GenieSoft.Application.Enseignants.Queries.ObtenirContenuDocumentEnseignant;

public sealed record ObtenirContenuDocumentEnseignantQuery(Guid EtablissementId, Guid EnseignantId, Guid DocumentId) : IRequest<DocumentEnseignantContenuDto>;
