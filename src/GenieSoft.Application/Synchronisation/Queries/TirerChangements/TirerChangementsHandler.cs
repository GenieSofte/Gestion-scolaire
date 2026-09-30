using GenieSoft.Contracts.Synchronisation;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Synchronisation.Queries.TirerChangements;

public sealed class TirerChangementsHandler : IRequestHandler<TirerChangementsQuery, TirerChangementsReponseDto>
{
    private readonly IChangementServeurRepository _changementsServeur;
    private readonly IRegistreEntitesSynchronisables _registre;

    public TirerChangementsHandler(IChangementServeurRepository changementsServeur, IRegistreEntitesSynchronisables registre)
    {
        _changementsServeur = changementsServeur;
        _registre = registre;
    }

    public async Task<TirerChangementsReponseDto> Handle(TirerChangementsQuery request, CancellationToken ct)
    {
        const int tailleMax = 500;

        var changementsServeur = await _changementsServeur.ObtenirDepuisAsync(request.EtablissementId, request.Curseur, tailleMax + 1, ct);
        var plusDeChangements = changementsServeur.Count > tailleMax;
        if (plusDeChangements)
        {
            changementsServeur = changementsServeur.Take(tailleMax).ToList();
        }

        var changementsSortants = new List<ChangementEntrantDto>();

        foreach (var changementServeur in changementsServeur)
        {
            if (EntitesSynchronisables.ObtenirType(changementServeur.NomTable) is null)
            {
                continue;
            }

            var entite = await _registre.ObtenirParIdAsync(changementServeur.NomTable, changementServeur.EnregistrementId, ct);
            if (entite is null)
            {
                continue;
            }

            var horodatages = entite.ObtenirHorodatagesChamps();
            var champs = FusionChampsHelper.ExtraireChamps(entite, horodatages.Keys);

            changementsSortants.Add(new ChangementEntrantDto(
                Guid.NewGuid(), changementServeur.NomTable, entite.Id, changementServeur.TypeOperation, champs, horodatages));
        }

        var nouveauCurseur = changementsServeur.Count > 0 ? changementsServeur[^1].NumeroSequence : request.Curseur;
        return new TirerChangementsReponseDto(changementsSortants, nouveauCurseur, plusDeChangements);
    }
}
