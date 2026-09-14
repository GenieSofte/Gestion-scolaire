using MediatR;

namespace GenieSoft.Application.DocumentsEleve.Commands.CreerDocumentEleve;

public sealed record CreerDocumentEleveCommand(
    Guid EtablissementId, Guid EleveId, Guid TypeDocumentId, bool Fourni, string? CheminFichier) : IRequest<Guid>;
