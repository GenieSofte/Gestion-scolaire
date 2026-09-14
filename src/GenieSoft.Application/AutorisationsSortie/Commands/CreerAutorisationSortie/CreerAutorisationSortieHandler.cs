using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.AutorisationsSortie.Commands.CreerAutorisationSortie;

public sealed class CreerAutorisationSortieHandler : IRequestHandler<CreerAutorisationSortieCommand, Guid>
{
    private readonly IAutorisationSortieRepository _autorisations;
    private readonly IEleveRepository _eleves;
    private readonly IUnitOfWork _uow;

    public CreerAutorisationSortieHandler(IAutorisationSortieRepository autorisations, IEleveRepository eleves, IUnitOfWork uow)
    {
        _autorisations = autorisations;
        _eleves = eleves;
        _uow = uow;
    }

    public async Task<Guid> Handle(CreerAutorisationSortieCommand request, CancellationToken ct)
    {
        var eleve = await _eleves.ObtenirParIdAsync(request.EleveId, request.EtablissementId, ct);
        if (eleve is null)
            throw new RessourceReferenceeIntrouvableException("élève");

        var autorisation = new AutorisationSortie(
            request.EtablissementId, request.EleveId, request.Date, request.NomPersonneAutorisee,
            request.HeureDebut, request.HeureFin, request.Motif, request.TelephonePersonneAutorisee,
            request.ConsentementParentPapier, request.EnregistrePar);

        _autorisations.Ajouter(autorisation);
        await _uow.EnregistrerAsync(ct);

        return autorisation.Id;
    }
}
