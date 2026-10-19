using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Presences.Commands.CreerPresence;

public sealed class CreerPresenceHandler : IRequestHandler<CreerPresenceCommand, Guid>
{
    private readonly IPresenceRepository _presences;
    private readonly IEleveRepository _eleves;
    private readonly IClasseRepository _classes;
    private readonly IMotifAbsenceRepository _motifs;
    private readonly IMatiereRepository _matieres;
    private readonly IUnitOfWork _uow;

    public CreerPresenceHandler(
        IPresenceRepository presences, IEleveRepository eleves, IClasseRepository classes,
        IMotifAbsenceRepository motifs, IMatiereRepository matieres, IUnitOfWork uow)
    {
        _presences = presences;
        _eleves = eleves;
        _classes = classes;
        _motifs = motifs;
        _matieres = matieres;
        _uow = uow;
    }

    public async Task<Guid> Handle(CreerPresenceCommand request, CancellationToken ct)
    {
        var eleve = await _eleves.ObtenirParIdAsync(request.EleveId, request.EtablissementId, ct);
        if (eleve is null)
            throw new RessourceReferenceeIntrouvableException("élève");

        var classe = await _classes.ObtenirParIdAsync(request.ClasseId, request.EtablissementId, ct);
        if (classe is null)
            throw new RessourceReferenceeIntrouvableException("classe");

        if (request.MotifAbsenceId.HasValue)
        {
            var motif = await _motifs.ObtenirParIdAsync(request.MotifAbsenceId.Value, ct);
            if (motif is null || (!motif.Systeme && motif.EtablissementId != request.EtablissementId))
                throw new RessourceReferenceeIntrouvableException("motif d'absence");
        }

        if (request.MatiereId.HasValue)
        {
            var matiere = await _matieres.ObtenirParIdAsync(request.MatiereId.Value, request.EtablissementId, ct);
            if (matiere is null)
                throw new RessourceReferenceeIntrouvableException("matière");
            if (matiere.EstSupprime)
                throw new ErreurValidationException([$"« {matiere.Nom} » a été archivée et ne peut plus être associée à une présence."]);
        }

        var presence = new Presence(
            request.EtablissementId, request.EleveId, request.ClasseId, request.Date, request.Statut,
            request.MotifAbsenceId, justificationStatut: null, request.EnregistrePar, request.MatiereId);

        _presences.Ajouter(presence);
        await _uow.EnregistrerAsync(ct);

        return presence.Id;
    }
}
