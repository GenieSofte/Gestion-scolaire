using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Utilisateurs.Queries.ObtenirEtatCodesSecours;

public sealed class ObtenirEtatCodesSecoursHandler : IRequestHandler<ObtenirEtatCodesSecoursQuery, EtatCodesSecoursDto>
{
    private readonly ICodeSecoursRepository _codes;

    public ObtenirEtatCodesSecoursHandler(ICodeSecoursRepository codes) => _codes = codes;

    public async Task<EtatCodesSecoursDto> Handle(ObtenirEtatCodesSecoursQuery request, CancellationToken ct)
    {
        var codes = await _codes.ObtenirParUtilisateurAsync(request.UtilisateurId, request.EtablissementId, ct);
        return new EtatCodesSecoursDto(codes.Count(c => !c.EstUtilise), codes.Count == 0 ? null : codes.Max(c => c.GenereLe));
    }
}
