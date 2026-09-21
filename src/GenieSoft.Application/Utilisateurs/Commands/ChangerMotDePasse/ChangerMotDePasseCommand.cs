using MediatR;

namespace GenieSoft.Application.Utilisateurs.Commands.ChangerMotDePasse;

public sealed record ChangerMotDePasseCommand(Guid EtablissementId, Guid UtilisateurId, string MotDePasseActuel, string NouveauMotDePasse)
    : IRequest;
