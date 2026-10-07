using MediatR;

namespace GenieSoft.Application.DocumentsGeneres.Commands.SupprimerDocumentGenere;

public sealed record SupprimerDocumentGenereCommand(Guid EtablissementId, Guid DocumentId) : IRequest<Unit>;
