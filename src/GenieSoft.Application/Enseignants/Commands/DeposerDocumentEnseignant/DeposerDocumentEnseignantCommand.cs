using MediatR;

namespace GenieSoft.Application.Enseignants.Commands.DeposerDocumentEnseignant;

public sealed record DeposerDocumentEnseignantCommand(
    Guid EtablissementId,
    Guid EnseignantId,
    string Type,
    string NomFichier,
    string TypeContenu,
    byte[] Contenu) : IRequest<Guid>;
