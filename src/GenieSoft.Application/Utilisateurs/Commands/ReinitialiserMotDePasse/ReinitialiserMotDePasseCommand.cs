using MediatR;

namespace GenieSoft.Application.Utilisateurs.Commands.ReinitialiserMotDePasse;

public sealed record ReinitialiserMotDePasseCommand(Guid EtablissementId, Guid UtilisateurCibleId, string MotDePasseTemporaire, Guid AdministrateurId)
    : IRequest<Unit>;
