using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.BaremesNotation.Queries.ObtenirBaremesNotation;

public sealed class ObtenirBaremesNotationHandler : IRequestHandler<ObtenirBaremesNotationQuery, IReadOnlyList<BaremeNotationDto>>
{
    private readonly IBaremeNotationRepository _baremes;

    public ObtenirBaremesNotationHandler(IBaremeNotationRepository baremes) => _baremes = baremes;

    public async Task<IReadOnlyList<BaremeNotationDto>> Handle(ObtenirBaremesNotationQuery request, CancellationToken ct)
    {
        var baremes = await _baremes.ObtenirTousAsync(request.EtablissementId, ct);
        return baremes
            .Select(b => new BaremeNotationDto(b.Id, b.NoteMaximale, b.RegleArrondi, b.Systeme))
            .ToList();
    }
}
