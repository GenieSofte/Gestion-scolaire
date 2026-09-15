using System.Text.Json;
using GenieSoft.Contracts.Synchronisation;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Synchronisation.Queries.TirerChangements;

public sealed class TirerChangementsHandler : IRequestHandler<TirerChangementsQuery, TirerChangementsReponseDto>
{
    private readonly IChangementServeurRepository _changementsServeur;
    private readonly IEleveRepository _eleves;

    public TirerChangementsHandler(IChangementServeurRepository changementsServeur, IEleveRepository eleves)
    {
        _changementsServeur = changementsServeur;
        _eleves = eleves;
    }

    public async Task<TirerChangementsReponseDto> Handle(TirerChangementsQuery request, CancellationToken ct)
    {
        var changementsServeur = await _changementsServeur.ObtenirDepuisAsync(request.EtablissementId, request.Curseur, ct);
        var changementsSortants = new List<ChangementEntrantDto>();

        foreach (var changementServeur in changementsServeur)
        {
            if (changementServeur.NomTable != "eleve")
            {
                continue;
            }

            var eleve = await _eleves.ObtenirParIdAsync(changementServeur.EnregistrementId, request.EtablissementId, ct);
            if (eleve is null)
            {
                continue;
            }

            var champs = new Dictionary<string, JsonElement>
            {
                [nameof(eleve.NumeroMatricule)] = JsonSerializer.SerializeToElement(eleve.NumeroMatricule),
                [nameof(eleve.Prenom)] = JsonSerializer.SerializeToElement(eleve.Prenom),
                [nameof(eleve.Nom)] = JsonSerializer.SerializeToElement(eleve.Nom),
                [nameof(eleve.DateNaissance)] = JsonSerializer.SerializeToElement(eleve.DateNaissance),
                [nameof(eleve.StatutEleveId)] = JsonSerializer.SerializeToElement(eleve.StatutEleveId),
                [nameof(eleve.Sexe)] = JsonSerializer.SerializeToElement(eleve.Sexe),
                [nameof(eleve.EstSupprime)] = JsonSerializer.SerializeToElement(eleve.EstSupprime),
            };

            changementsSortants.Add(new ChangementEntrantDto(
                Guid.NewGuid(), "eleve", eleve.Id, changementServeur.TypeOperation, champs, eleve.ObtenirHorodatagesChamps()));
        }

        var nouveauCurseur = changementsServeur.Count > 0 ? changementsServeur[^1].NumeroSequence : request.Curseur;
        return new TirerChangementsReponseDto(changementsSortants, nouveauCurseur);
    }
}
