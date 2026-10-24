using MediatR;

namespace GenieSoft.Application.Utilisateurs.Commands.ChangerMonMotDePasse;

public sealed record ChangerMonMotDePasseCommand(Guid EtablissementId, Guid UtilisateurId, string AncienMotDePasse, string NouveauMotDePasse)
    : IRequest<ChangerMonMotDePasseResult>;

/// <summary>Changer son mot de passe révoque tous les jetons déjà émis (tampon de sécurité renouvelé), y compris celui de la session en
/// cours : ce nouveau jeton la prolonge, les autres sessions (un poste resté ouvert, un jeton volé) doivent se reconnecter.</summary>
public sealed record ChangerMonMotDePasseResult(string Token);
