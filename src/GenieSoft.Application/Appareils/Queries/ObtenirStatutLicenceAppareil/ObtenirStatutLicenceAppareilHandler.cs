using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Appareils.Queries.ObtenirStatutLicenceAppareil;

public sealed class ObtenirStatutLicenceAppareilHandler : IRequestHandler<ObtenirStatutLicenceAppareilQuery, StatutLicenceAppareilDto>
{
    /// <summary>72 heures : le temps que l'opérateur traite une nouvelle demande sans
    /// interrompre un établissement en plein fonctionnement (voir spec, section "Modèle
    /// de données").</summary>
    private static readonly TimeSpan DelaiDeGrace = TimeSpan.FromHours(72);

    private readonly IAppareilRepository _appareils;

    public ObtenirStatutLicenceAppareilHandler(IAppareilRepository appareils) => _appareils = appareils;

    public async Task<StatutLicenceAppareilDto> Handle(ObtenirStatutLicenceAppareilQuery request, CancellationToken ct)
    {
        var appareil = await _appareils.ObtenirParIdAsync(request.AppareilId, request.EtablissementId, ct);
        if (appareil is null)
            throw new RessourceReferenceeIntrouvableException("appareil");

        return new StatutLicenceAppareilDto(appareil.StatutLicence, appareil.EstBloque(DateTime.UtcNow, DelaiDeGrace));
    }
}
