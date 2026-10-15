using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.PeriodesNotation.Queries.ObtenirPeriodesNotation;

public sealed class ObtenirPeriodesNotationHandler : IRequestHandler<ObtenirPeriodesNotationQuery, IReadOnlyList<PeriodeNotationDto>>
{
    private readonly IPeriodeNotationRepository _periodes;
    private readonly IDateTimeProvider _horloge;

    public ObtenirPeriodesNotationHandler(IPeriodeNotationRepository periodes, IDateTimeProvider horloge)
    {
        _periodes = periodes;
        _horloge = horloge;
    }

    public async Task<IReadOnlyList<PeriodeNotationDto>> Handle(ObtenirPeriodesNotationQuery request, CancellationToken ct)
    {
        var periodes = await _periodes.ObtenirToutesAsync(request.EtablissementId, ct);
        return periodes
            .Select(p => new PeriodeNotationDto(p.Id, p.AnneeScolaireId, p.Nom, p.DateDebut, p.DateFin, p.Cloturee, p.EstEnCoursLe(_horloge.Maintenant)))
            .ToList();
    }
}
