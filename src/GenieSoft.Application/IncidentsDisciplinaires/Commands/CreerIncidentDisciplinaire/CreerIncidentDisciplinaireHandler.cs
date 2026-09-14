using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.IncidentsDisciplinaires.Commands.CreerIncidentDisciplinaire;

public sealed class CreerIncidentDisciplinaireHandler : IRequestHandler<CreerIncidentDisciplinaireCommand, Guid>
{
    private readonly IIncidentDisciplinaireRepository _incidents;
    private readonly IEleveRepository _eleves;
    private readonly IClasseRepository _classes;
    private readonly ITypeIncidentRepository _typesIncident;
    private readonly IUnitOfWork _uow;

    public CreerIncidentDisciplinaireHandler(
        IIncidentDisciplinaireRepository incidents, IEleveRepository eleves, IClasseRepository classes,
        ITypeIncidentRepository typesIncident, IUnitOfWork uow)
    {
        _incidents = incidents;
        _eleves = eleves;
        _classes = classes;
        _typesIncident = typesIncident;
        _uow = uow;
    }

    public async Task<Guid> Handle(CreerIncidentDisciplinaireCommand request, CancellationToken ct)
    {
        var eleve = await _eleves.ObtenirParIdAsync(request.EleveId, request.EtablissementId, ct);
        if (eleve is null)
            throw new RessourceReferenceeIntrouvableException("élève");

        if (request.ClasseId.HasValue)
        {
            var classe = await _classes.ObtenirParIdAsync(request.ClasseId.Value, request.EtablissementId, ct);
            if (classe is null)
                throw new RessourceReferenceeIntrouvableException("classe");
        }

        var typeIncident = await _typesIncident.ObtenirParIdAsync(request.TypeIncidentId, ct);
        if (typeIncident is null || (!typeIncident.Systeme && typeIncident.EtablissementId != request.EtablissementId))
            throw new RessourceReferenceeIntrouvableException("type d'incident");

        var incident = new IncidentDisciplinaire(
            request.EtablissementId, request.EleveId, request.TypeIncidentId, request.Date,
            request.ClasseId, request.Lieu, request.Gravite, request.Description);

        _incidents.Ajouter(incident);
        await _uow.EnregistrerAsync(ct);

        return incident.Id;
    }
}
