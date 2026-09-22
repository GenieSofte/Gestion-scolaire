using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Utilisateurs.Commands.ReinitialiserMotDePasse;

public sealed class ReinitialiserMotDePasseHandler : IRequestHandler<ReinitialiserMotDePasseCommand, Unit>
{
    private readonly IUtilisateurRepository _utilisateurs;
    private readonly IPasswordHasher _hasher;
    private readonly IDateTimeProvider _horloge;
    private readonly IUnitOfWork _uow;

    public ReinitialiserMotDePasseHandler(IUtilisateurRepository utilisateurs, IPasswordHasher hasher, IDateTimeProvider horloge, IUnitOfWork uow)
    {
        _utilisateurs = utilisateurs;
        _hasher = hasher;
        _horloge = horloge;
        _uow = uow;
    }

    public async Task<Unit> Handle(ReinitialiserMotDePasseCommand request, CancellationToken ct)
    {
        // Portée établissement : une cible d'un autre établissement est indiscernable d'un identifiant inexistant.
        var cible = await _utilisateurs.ObtenirParIdAsync(request.UtilisateurCibleId, request.EtablissementId, ct)
            ?? throw new RessourceReferenceeIntrouvableException("Utilisateur");

        cible.ReinitialiserMotDePasse(_hasher.Hacher(request.MotDePasseTemporaire), _horloge.Maintenant);
        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
