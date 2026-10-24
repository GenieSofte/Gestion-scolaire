using MediatR;

namespace GenieSoft.Application.Utilisateurs.Commands.RecupererCompteParCodeSecours;

/// <summary>Écran « Mot de passe oublié » : sans être connecté, un administrateur choisit un nouveau mot de passe avec un de ses codes de secours.</summary>
public sealed record RecupererCompteParCodeSecoursCommand(Guid EtablissementId, string NomUtilisateur, string CodeSecours, string NouveauMotDePasse)
    : IRequest<RecupererCompteParCodeSecoursResult>;

/// <param name="CodesRestants">Codes encore utilisables après celui-ci (l'écran invite à en générer de nouveaux s'il en reste peu).</param>
public sealed record RecupererCompteParCodeSecoursResult(int CodesRestants);
