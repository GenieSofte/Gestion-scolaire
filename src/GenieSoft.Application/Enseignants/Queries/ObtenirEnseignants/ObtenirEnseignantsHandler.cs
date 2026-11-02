using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Enseignants.Queries.ObtenirEnseignants;

public sealed class ObtenirEnseignantsHandler : IRequestHandler<ObtenirEnseignantsQuery, IReadOnlyList<EnseignantDto>>
{
    private readonly IEnseignantRepository _enseignants;
    private readonly IEnseignantMatiereRepository _enseignantsMatieres;

    public ObtenirEnseignantsHandler(IEnseignantRepository enseignants, IEnseignantMatiereRepository enseignantsMatieres)
    {
        _enseignants = enseignants;
        _enseignantsMatieres = enseignantsMatieres;
    }

    public async Task<IReadOnlyList<EnseignantDto>> Handle(ObtenirEnseignantsQuery request, CancellationToken ct)
    {
        var enseignants = await _enseignants.ObtenirTousAsync(request.EtablissementId, ct);
        var matieresParEnseignant = (await _enseignantsMatieres.ObtenirToutesAsync(request.EtablissementId, ct))
            .GroupBy(em => em.EnseignantId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<Guid>)g.Select(em => em.MatiereId).ToList());

        return enseignants
            .Select(e => new EnseignantDto(
                e.Id, e.Prenom, e.Nom, e.StatutEnseignantId, e.Actif,
                e.CodeEnseignant, e.Sexe, e.Telephone, e.Qualification, e.Specialite,
                e.Email, matieresParEnseignant.GetValueOrDefault(e.Id, []),
                request.VoitNumeroCarteIdentite ? e.NumeroCarteIdentite : null, e.AnneesExperience))
            .ToList();
    }
}
