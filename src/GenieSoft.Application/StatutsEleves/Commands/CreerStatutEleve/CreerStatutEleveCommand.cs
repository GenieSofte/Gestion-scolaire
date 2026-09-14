using MediatR;

namespace GenieSoft.Application.StatutsEleves.Commands.CreerStatutEleve;

public sealed record CreerStatutEleveCommand(string Code, string Libelle, bool Systeme, Guid? EtablissementId)
    : IRequest<Guid>;
