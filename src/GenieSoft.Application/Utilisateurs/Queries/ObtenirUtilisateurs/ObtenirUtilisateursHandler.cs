using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Utilisateurs.Queries.ObtenirUtilisateurs;

public sealed class ObtenirUtilisateursHandler : IRequestHandler<ObtenirUtilisateursQuery, IReadOnlyList<UtilisateurResumeDto>>
{
    private readonly IUtilisateurRepository _utilisateurs;

    public ObtenirUtilisateursHandler(IUtilisateurRepository utilisateurs) => _utilisateurs = utilisateurs;

    public async Task<IReadOnlyList<UtilisateurResumeDto>> Handle(ObtenirUtilisateursQuery request, CancellationToken ct)
    {
        var utilisateurs = await _utilisateurs.ObtenirTousAsync(request.EtablissementId, ct);
        return utilisateurs
            .Select(u => new UtilisateurResumeDto(
                u.Id, u.NomUtilisateur, u.NomComplet, u.Actif,
                u.Telephone, u.Email, u.DerniereConnexion, u.TentativesEchec, u.VerrouilleJusquA))
            .ToList();
    }
}
