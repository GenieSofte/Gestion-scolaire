using MediatR;

namespace GenieSoft.Application.Utilisateurs.Commands.GenererCodesSecours;

/// <summary>Nouvelle série de codes de secours pour le compte connecté ; confirmée par son mot de passe actuel (elle annule la précédente).</summary>
public sealed record GenererCodesSecoursCommand(Guid EtablissementId, Guid UtilisateurId, string MotDePasseActuel) : IRequest<GenererCodesSecoursResult>;

/// <param name="Codes">Les codes en clair, formatés « XXXX-XXXX-XXXX » — rendus UNE seule fois, jamais relisibles ensuite.</param>
public sealed record GenererCodesSecoursResult(IReadOnlyList<string> Codes, DateTime GenereLe);
