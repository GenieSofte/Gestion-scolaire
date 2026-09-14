using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.AlertesAbsence.Commands.CreerAlerteAbsence;

public sealed class CreerAlerteAbsenceHandler : IRequestHandler<CreerAlerteAbsenceCommand, Guid>
{
    private readonly IAlerteAbsenceRepository _alertes;
    private readonly IEleveRepository _eleves;
    private readonly IUnitOfWork _uow;

    public CreerAlerteAbsenceHandler(IAlerteAbsenceRepository alertes, IEleveRepository eleves, IUnitOfWork uow)
    {
        _alertes = alertes;
        _eleves = eleves;
        _uow = uow;
    }

    public async Task<Guid> Handle(CreerAlerteAbsenceCommand request, CancellationToken ct)
    {
        var eleve = await _eleves.ObtenirParIdAsync(request.EleveId, request.EtablissementId, ct);
        if (eleve is null)
            throw new RessourceReferenceeIntrouvableException("élève");

        var alerte = new AlerteAbsence(request.EtablissementId, request.EleveId, request.TypeAlerte, request.SeuilAtteint, request.Message);

        _alertes.Ajouter(alerte);
        await _uow.EnregistrerAsync(ct);

        return alerte.Id;
    }
}
