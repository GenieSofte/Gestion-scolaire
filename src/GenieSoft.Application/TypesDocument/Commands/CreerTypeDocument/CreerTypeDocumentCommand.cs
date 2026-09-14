using MediatR;

namespace GenieSoft.Application.TypesDocument.Commands.CreerTypeDocument;

public sealed record CreerTypeDocumentCommand(string Nom, bool Obligatoire, bool Systeme, Guid? EtablissementId) : IRequest<Guid>;
