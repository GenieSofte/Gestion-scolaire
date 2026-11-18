using MediatR;

namespace GenieSoft.Application.Utilisateurs.Commands.ChangerStatutActifUtilisateur;

public sealed record ChangerStatutActifUtilisateurCommand(Guid EtablissementId, Guid UtilisateurId, bool Actif, Guid? ActeurId = null) : IRequest<Unit>;
