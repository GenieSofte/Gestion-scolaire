using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Enseignants.Queries.ObtenirEnseignants;

public sealed class ObtenirEnseignantsHandler : IRequestHandler<ObtenirEnseignantsQuery, IReadOnlyList<EnseignantDto>>
{
    private readonly IEnseignantRepository _enseignants;

    public ObtenirEnseignantsHandler(IEnseignantRepository enseignants) => _enseignants = enseignants;

    public async Task<IReadOnlyList<EnseignantDto>> Handle(ObtenirEnseignantsQuery request, CancellationToken ct)
    {
        var enseignants = await _enseignants.ObtenirTousAsync(request.EtablissementId, ct);
        return enseignants
            .Select(e => new EnseignantDto(
                e.Id, e.Prenom, e.Nom, e.StatutEnseignantId, e.Actif,
                e.CodeEnseignant, e.Sexe, e.Telephone, e.Qualification, e.Specialite))
            .ToList();
    }
}
