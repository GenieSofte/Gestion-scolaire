using MediatR;

namespace GenieSoft.Application.Utilisateurs.Commands.ChangerMonMotDePasse;

public sealed record ChangerMonMotDePasseCommand(Guid EtablissementId, Guid UtilisateurId, string AncienMotDePasse, string NouveauMotDePasse)
    : IRequest<Unit>;
