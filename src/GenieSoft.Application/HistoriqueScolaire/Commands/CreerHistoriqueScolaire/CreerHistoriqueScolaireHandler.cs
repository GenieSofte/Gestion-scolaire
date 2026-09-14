using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.HistoriqueScolaire.Commands.CreerHistoriqueScolaire;

public sealed class CreerHistoriqueScolaireHandler : IRequestHandler<CreerHistoriqueScolaireCommand, Guid>
{
    private readonly IHistoriqueScolaireRepository _historiques;
    private readonly IEleveRepository _eleves;
    private readonly IUnitOfWork _uow;

    public CreerHistoriqueScolaireHandler(IHistoriqueScolaireRepository historiques, IEleveRepository eleves, IUnitOfWork uow)
    {
        _historiques = historiques;
        _eleves = eleves;
        _uow = uow;
    }

    public async Task<Guid> Handle(CreerHistoriqueScolaireCommand request, CancellationToken ct)
    {
        var eleve = await _eleves.ObtenirParIdAsync(request.EleveId, request.EtablissementId, ct);
        if (eleve is null)
            throw new RessourceReferenceeIntrouvableException("élève");

        var historique = new Domain.Entities.HistoriqueScolaire(
            request.EtablissementId, request.EleveId, request.AnneeScolaire, request.NomEtablissement, request.NiveauClasse,
            request.MoyenneGenerale, request.Rang, request.Decision);

        _historiques.Ajouter(historique);
        await _uow.EnregistrerAsync(ct);

        return historique.Id;
    }
}
