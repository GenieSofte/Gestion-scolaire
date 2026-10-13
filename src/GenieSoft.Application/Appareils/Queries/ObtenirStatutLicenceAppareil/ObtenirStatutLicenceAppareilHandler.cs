using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Appareils.Queries.ObtenirStatutLicenceAppareil;

public sealed class ObtenirStatutLicenceAppareilHandler : IRequestHandler<ObtenirStatutLicenceAppareilQuery, StatutLicenceAppareilDto>
{
    private readonly IAppareilRepository _appareils;

    public ObtenirStatutLicenceAppareilHandler(IAppareilRepository appareils) => _appareils = appareils;

    public async Task<StatutLicenceAppareilDto> Handle(ObtenirStatutLicenceAppareilQuery request, CancellationToken ct)
    {
        var appareil = await _appareils.ObtenirParIdAsync(request.AppareilId, request.EtablissementId, ct);
        if (appareil is null)
            throw new RessourceReferenceeIntrouvableException("appareil");

        var (statut, bloque) = appareil.EvaluerLicencePour(null, DateTime.UtcNow, LicenceAppareilConstantes.DelaiDeGrace);
        return new StatutLicenceAppareilDto(statut, bloque);
    }
}
