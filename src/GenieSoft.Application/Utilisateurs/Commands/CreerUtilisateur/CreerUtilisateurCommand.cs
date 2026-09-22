using MediatR;

namespace GenieSoft.Application.Utilisateurs.Commands.CreerUtilisateur;

public sealed record CreerUtilisateurCommand(Guid EtablissementId, string NomUtilisateur, string MotDePasse, string NomComplet, Guid? CreePar = null)
    : IRequest<Guid>;
