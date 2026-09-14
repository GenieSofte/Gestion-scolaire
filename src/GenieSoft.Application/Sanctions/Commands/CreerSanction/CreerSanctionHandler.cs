using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Sanctions.Commands.CreerSanction;

public sealed class CreerSanctionHandler : IRequestHandler<CreerSanctionCommand, Guid>
{
    private readonly ISanctionRepository _sanctions;
    private readonly IIncidentDisciplinaireRepository _incidents;
    private readonly IEleveRepository _eleves;
    private readonly ITypeSanctionRepository _typesSanction;
    private readonly IUnitOfWork _uow;

    public CreerSanctionHandler(
        ISanctionRepository sanctions, IIncidentDisciplinaireRepository incidents, IEleveRepository eleves,
        ITypeSanctionRepository typesSanction, IUnitOfWork uow)
    {
        _sanctions = sanctions;
        _incidents = incidents;
        _eleves = eleves;
        _typesSanction = typesSanction;
        _uow = uow;
    }

    public async Task<Guid> Handle(CreerSanctionCommand request, CancellationToken ct)
    {
        var incident = await _incidents.ObtenirParIdAsync(request.IncidentId, request.EtablissementId, ct);
        if (incident is null)
            throw new RessourceReferenceeIntrouvableException("incident disciplinaire");

        var eleve = await _eleves.ObtenirParIdAsync(request.EleveId, request.EtablissementId, ct);
        if (eleve is null)
            throw new RessourceReferenceeIntrouvableException("élève");

        if (incident.EleveId != request.EleveId)
            throw new ErreurValidationException(new[] { "L'élève de la sanction doit correspondre à l'élève de l'incident disciplinaire." });

        var typeSanction = await _typesSanction.ObtenirParIdAsync(request.TypeSanctionId, ct);
        if (typeSanction is null || (!typeSanction.Systeme && typeSanction.EtablissementId != request.EtablissementId))
            throw new RessourceReferenceeIntrouvableException("type de sanction");

        var sanction = new Sanction(
            request.EtablissementId, request.IncidentId, request.EleveId, request.TypeSanctionId,
            request.DateDebut, request.DateFin, request.DecidePar);

        _sanctions.Ajouter(sanction);
        await _uow.EnregistrerAsync(ct);

        return sanction.Id;
    }
}
