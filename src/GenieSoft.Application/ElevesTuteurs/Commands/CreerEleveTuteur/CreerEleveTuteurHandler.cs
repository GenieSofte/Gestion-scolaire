using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.ElevesTuteurs.Commands.CreerEleveTuteur;

public sealed class CreerEleveTuteurHandler : IRequestHandler<CreerEleveTuteurCommand, Guid>
{
    private readonly IEleveTuteurRepository _eleveTuteurs;
    private readonly IEleveRepository _eleves;
    private readonly ITuteurRepository _tuteurs;
    private readonly IUnitOfWork _uow;

    public CreerEleveTuteurHandler(IEleveTuteurRepository eleveTuteurs, IEleveRepository eleves, ITuteurRepository tuteurs, IUnitOfWork uow)
    {
        _eleveTuteurs = eleveTuteurs;
        _eleves = eleves;
        _tuteurs = tuteurs;
        _uow = uow;
    }

    public async Task<Guid> Handle(CreerEleveTuteurCommand request, CancellationToken ct)
    {
        var eleve = await _eleves.ObtenirParIdAsync(request.EleveId, request.EtablissementId, ct);
        if (eleve is null)
            throw new RessourceReferenceeIntrouvableException("élève");

        var tuteur = await _tuteurs.ObtenirParIdAsync(request.TuteurId, request.EtablissementId, ct);
        if (tuteur is null)
            throw new RessourceReferenceeIntrouvableException("tuteur");

        var eleveTuteur = new EleveTuteur(request.EtablissementId, request.EleveId, request.TuteurId, request.ContactUrgence, request.OrdrePriorite);

        _eleveTuteurs.Ajouter(eleveTuteur);
        await _uow.EnregistrerAsync(ct);

        return eleveTuteur.Id;
    }
}
