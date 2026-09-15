using System.Net.Http.Json;
using System.Text.Json;
using GenieSoft.Contracts.Synchronisation;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

public sealed record ResultatSynchronisation(int EnvoyesAvecSucces, int Recus, int Conflits);

/// <summary>
/// Le cycle complet côté client (spec "Côté serveur — le cycle complet") :
/// pousse l'Outbox, tire les changements distants, les applique
/// localement via FusionChampsHelper. Ne gère PAS ici l'appel à
/// /api/journaux-synchronisation/commencer|terminer|echouer (existant,
/// hors périmètre de la preuve minimale de ce plan).
/// </summary>
public sealed class MoteurSynchronisation
{
    private readonly GenieSoftLocalDbContext _contexte;

    public MoteurSynchronisation(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public async Task<ResultatSynchronisation> SynchroniserAsync(Guid appareilId, HttpClient client, long curseurActuel, CancellationToken ct)
    {
        var enAttente = await _contexte.ChangementsSortants.Where(c => !c.EstEnvoye).ToListAsync(ct);
        var envoyesAvecSucces = 0;
        var conflits = 0;

        if (enAttente.Count > 0)
        {
            var changementsDto = enAttente.Select(c => new ChangementEntrantDto(
                c.Id, c.NomTable, c.EnregistrementId, c.TypeOperation,
                JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(c.ChampsJson)!,
                JsonSerializer.Deserialize<Dictionary<string, DateTime>>(c.HorodatagesChampsJson)!)).ToList();

            var reponsePush = await client.PostAsJsonAsync("api/sync/push", new PousserChangementsRequeteDto(appareilId, changementsDto), ct);
            reponsePush.EnsureSuccessStatusCode();
            var resultatPush = await reponsePush.Content.ReadFromJsonAsync<PousserChangementsReponseDto>(cancellationToken: ct)
                ?? throw new InvalidOperationException("Réponse de /api/sync/push vide.");

            foreach (var resultat in resultatPush.Resultats)
            {
                var ligne = enAttente.First(c => c.Id == resultat.IdChangementClient);
                ligne.MarquerEnvoye();
                if (resultat.Statut == "Conflit")
                {
                    conflits++;
                }
                else
                {
                    envoyesAvecSucces++;
                }
            }

            await _contexte.SaveChangesAsync(ct);
        }

        var reponsePull = await client.GetFromJsonAsync<TirerChangementsReponseDto>($"api/sync/pull?curseur={curseurActuel}", ct)
            ?? throw new InvalidOperationException("Réponse de /api/sync/pull vide.");

        foreach (var changement in reponsePull.Changements)
        {
            if (changement.NomTable != "eleve")
            {
                continue;
            }

            var eleveLocal = await _contexte.Eleves.FirstOrDefaultAsync(e => e.Id == changement.EnregistrementId, ct);
            if (eleveLocal is null && changement.TypeOperation == "Creation")
            {
                var champs = changement.Champs;
                var nouvelEleve = new Eleve(
                    changement.EnregistrementId,
                    champs.ContainsKey("EtablissementId") ? champs["EtablissementId"].Deserialize<Guid>() : Guid.Empty,
                    champs[nameof(Eleve.NumeroMatricule)].Deserialize<string>()!,
                    champs[nameof(Eleve.Prenom)].Deserialize<string>()!,
                    champs[nameof(Eleve.Nom)].Deserialize<string>()!,
                    champs[nameof(Eleve.DateNaissance)].Deserialize<DateTime>(),
                    champs[nameof(Eleve.StatutEleveId)].Deserialize<Guid>(),
                    champs[nameof(Eleve.Sexe)].Deserialize<string?>());
                _contexte.Eleves.Add(nouvelEleve);
            }
            else if (eleveLocal is not null)
            {
                FusionChampsHelper.AppliquerChangement(eleveLocal, changement.Champs, changement.HorodatagesChamps);
            }
        }

        await _contexte.SaveChangesAsync(ct);

        return new ResultatSynchronisation(envoyesAvecSucces, reponsePull.Changements.Count, conflits);
    }
}
