using MediatR;

namespace GenieSoft.Application.Utilisateurs.Commands.TransmettreAdministrationPrincipale;

/// <summary>L'administrateur principal (<paramref name="ActeurId"/>) transmet son titre à un autre administrateur actif, confirmé par
/// son mot de passe. Il reste administrateur : seul le titre change de main (RAPPORT.md §154).</summary>
public sealed record TransmettreAdministrationPrincipaleCommand(Guid EtablissementId, Guid ActeurId, Guid SuccesseurId, string MotDePasse)
    : IRequest<Unit>;
