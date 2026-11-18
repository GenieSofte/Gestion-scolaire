using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Interfaces;
using MediatR;

using GenieSoft.Application.Utilisateurs;

namespace GenieSoft.Application.Utilisateurs.Commands.ChangerStatutActifUtilisateur;

public sealed class ChangerStatutActifUtilisateurHandler : IRequestHandler<ChangerStatutActifUtilisateurCommand, Unit>
{
    private readonly IUtilisateurRepository _utilisateurs;
    private readonly IDateTimeProvider _horloge;
    private readonly IUnitOfWork _uow;

    public ChangerStatutActifUtilisateurHandler(IUtilisateurRepository utilisateurs, IDateTimeProvider horloge, IUnitOfWork uow)
    {
        _utilisateurs = utilisateurs;
        _horloge = horloge;
        _uow = uow;
    }

    public async Task<Unit> Handle(ChangerStatutActifUtilisateurCommand request, CancellationToken ct)
    {
        var utilisateur = await _utilisateurs.ObtenirParIdAsync(request.UtilisateurId, request.EtablissementId, ct);
        if (utilisateur is null)
            throw new RessourceReferenceeIntrouvableException("utilisateur");

        if (request.Actif)
            utilisateur.Activer(_horloge.Maintenant);
        else
        {
            ProtectionAdministrateurPrincipal.VerifierRoleOuStatut(utilisateur, request.ActeurId);
            utilisateur.Desactiver(_horloge.Maintenant);
        }

        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
