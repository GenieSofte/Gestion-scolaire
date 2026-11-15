using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.CreneauxEdt.Queries.ObtenirPeriodes;

public sealed record PeriodeEdtDto(Guid Id, Guid ClasseId, Guid AnneeScolaireId, DateTime DateDebut, DateTime DateFin, string? Libelle);

public sealed record ObtenirPeriodesEdtQuery(Guid EtablissementId, Guid ClasseId) : IRequest<IReadOnlyList<PeriodeEdtDto>>;

/// <summary>Lecture seule : les périodes se créent sur le poste et montent par la synchronisation.</summary>
public sealed class ObtenirPeriodesEdtHandler : IRequestHandler<ObtenirPeriodesEdtQuery, IReadOnlyList<PeriodeEdtDto>>
{
    private readonly IPeriodeEdtRepository _periodes;

    public ObtenirPeriodesEdtHandler(IPeriodeEdtRepository periodes) => _periodes = periodes;

    public async Task<IReadOnlyList<PeriodeEdtDto>> Handle(ObtenirPeriodesEdtQuery request, CancellationToken ct) =>
        (await _periodes.ObtenirParClasseAsync(request.ClasseId, request.EtablissementId, ct))
            .Select(p => new PeriodeEdtDto(p.Id, p.ClasseId, p.AnneeScolaireId, p.DateDebut, p.DateFin, p.Libelle))
            .ToList();
}
