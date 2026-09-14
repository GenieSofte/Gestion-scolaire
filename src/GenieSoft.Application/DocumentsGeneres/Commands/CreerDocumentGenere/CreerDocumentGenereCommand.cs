using MediatR;

namespace GenieSoft.Application.DocumentsGeneres.Commands.CreerDocumentGenere;

public sealed record CreerDocumentGenereCommand(Guid EtablissementId, Guid EleveId, string TypeDocument, Guid? GenerePar) : IRequest<Guid>;
