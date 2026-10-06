using MediatR;

namespace GenieSoft.Application.Utilisateurs.Commands.ChangerStatutActifUtilisateur;

public sealed record ChangerStatutActifUtilisateurCommand(Guid EtablissementId, Guid UtilisateurId, bool Actif) : IRequest<Unit>;
