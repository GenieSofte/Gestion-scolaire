using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Utilisateurs.Commands.CreerUtilisateur;

public sealed class CreerUtilisateurHandler : IRequestHandler<CreerUtilisateurCommand, Guid>
{
    private readonly IUtilisateurRepository _utilisateurs;
    private readonly IPasswordHasher _hasher;
    private readonly IUnitOfWork _uow;

    public CreerUtilisateurHandler(IUtilisateurRepository utilisateurs, IPasswordHasher hasher, IUnitOfWork uow)
    {
        _utilisateurs = utilisateurs;
        _hasher = hasher;
        _uow = uow;
    }

    public async Task<Guid> Handle(CreerUtilisateurCommand request, CancellationToken ct)
    {
        var existant = await _utilisateurs.ObtenirParNomUtilisateurAsync(request.NomUtilisateur, request.EtablissementId, ct);
        if (existant is not null)
            throw new NomUtilisateurDejaPrisException(request.NomUtilisateur);

        var utilisateur = new Utilisateur(
            request.EtablissementId,
            request.NomUtilisateur,
            _hasher.Hacher(request.MotDePasse),
            request.NomComplet);

        _utilisateurs.Ajouter(utilisateur);
        await _uow.EnregistrerAsync(ct);

        return utilisateur.Id;
    }
}
