using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.CreneauxEdt.Queries.ObtenirCreneaux;

public sealed class ObtenirCreneauxHandler : IRequestHandler<ObtenirCreneauxQuery, IReadOnlyList<CreneauEdtDto>>
{
    private readonly ICreneauEdtRepository _creneaux;

    public ObtenirCreneauxHandler(ICreneauEdtRepository creneaux) => _creneaux = creneaux;

    public async Task<IReadOnlyList<CreneauEdtDto>> Handle(ObtenirCreneauxQuery request, CancellationToken ct)
    {
        var creneaux = (await _creneaux.ObtenirTousAsync(request.EtablissementId, ct))
            .Where(c => !request.ClasseId.HasValue || c.ClasseId == request.ClasseId)
            .Where(c => !request.EnseignantId.HasValue || c.EnseignantId == request.EnseignantId)
            .Where(c => !request.AnneeScolaireId.HasValue || c.AnneeScolaireId == request.AnneeScolaireId);

        return creneaux
            .Select(c => new CreneauEdtDto(c.Id, c.ClasseId, c.MatiereId, c.EnseignantId, c.AnneeScolaireId, c.JourSemaine, c.HeureDebut, c.HeureFin, c.Salle, c.PeriodeEdtId))
            .ToList();
    }
}
