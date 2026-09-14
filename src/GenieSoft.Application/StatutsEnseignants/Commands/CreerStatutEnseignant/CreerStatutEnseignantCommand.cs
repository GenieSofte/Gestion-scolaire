using MediatR;

namespace GenieSoft.Application.StatutsEnseignants.Commands.CreerStatutEnseignant;

public sealed record CreerStatutEnseignantCommand(string Code, string Libelle, bool Systeme, Guid? EtablissementId)
    : IRequest<Guid>;
