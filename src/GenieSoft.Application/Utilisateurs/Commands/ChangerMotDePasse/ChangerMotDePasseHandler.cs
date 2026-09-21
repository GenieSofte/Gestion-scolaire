using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Utilisateurs.Commands.ChangerMotDePasse;

public sealed class ChangerMotDePasseHandler : IRequestHandler<ChangerMotDePasseCommand>
{
    private readonly IUtilisateurRepository _utilisateurs;
    private readonly IPasswordHasher _hasher;
    private readonly IDateTimeProvider _horloge;
    private readonly IUnitOfWork _uow;

    public ChangerMotDePasseHandler(IUtilisateurRepository utilisateurs, IPasswordHasher hasher, IDateTimeProvider horloge, IUnitOfWork uow)
    {
        _utilisateurs = utilisateurs;
        _hasher = hasher;
        _horloge = horloge;
        _uow = uow;
    }

    public async Task Handle(ChangerMotDePasseCommand request, CancellationToken ct)
    {
        var utilisateur = await _utilisateurs.ObtenirParIdAsync(request.UtilisateurId, request.EtablissementId, ct)
            ?? throw new RessourceReferenceeIntrouvableException("utilisateur");

        if (!_hasher.Verifier(request.MotDePasseActuel, utilisateur.MotDePasseHash))
            throw new MotDePasseActuelIncorrectException();

        utilisateur.ChangerMotDePasse(_hasher.Hacher(request.NouveauMotDePasse), _horloge.Maintenant);
        await _uow.EnregistrerAsync(ct);
    }
}
