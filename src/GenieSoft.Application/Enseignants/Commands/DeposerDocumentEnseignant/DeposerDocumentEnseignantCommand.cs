using MediatR;

namespace GenieSoft.Application.Enseignants.Commands.DeposerDocumentEnseignant;

/// <summary>Pas de type de contenu : le serveur le déduit des octets (ReglesDocumentEnseignant), il ne croit plus celui annoncé par
/// l'envoi.</summary>
public sealed record DeposerDocumentEnseignantCommand(
    Guid EtablissementId,
    Guid EnseignantId,
    string Type,
    string NomFichier,
    byte[] Contenu) : IRequest<Guid>;
