using System.Net.Http.Json;
using System.Text.Json;
using GenieSoft.Contracts.Synchronisation;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Interfaces;
using GenieSoft.Persistence.Commun;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

public sealed record ResultatSynchronisation(int EnvoyesAvecSucces, int Recus, int Conflits, long NouveauCurseur);

/// <summary>
/// Le cycle complet côté client (spec "Côté serveur — le cycle complet") :
/// pousse l'Outbox, tire les changements distants, les applique
/// localement via FusionChampsHelper et IRegistreEntitesSynchronisables —
/// générique pour toute table listée dans EntitesSynchronisables (feuille
/// de route de synchronisation, étape 5), plus seulement Eleve.
/// </summary>
public sealed class MoteurSynchronisation
{
    private readonly GenieSoftLocalDbContext _contexte;
    private readonly IRegistreEntitesSynchronisables _registre;

    public MoteurSynchronisation(GenieSoftLocalDbContext contexte)
    {
        _contexte = contexte;
        _registre = new RegistreEntitesSynchronisablesEf(contexte);
    }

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
            var typeEntite = EntitesSynchronisables.ObtenirType(changement.NomTable);
            if (typeEntite is null)
            {
                continue;
            }

            var entiteLocale = await _registre.ObtenirParIdAsync(changement.NomTable, changement.EnregistrementId, ct);
            if (entiteLocale is null && changement.TypeOperation == "Creation")
            {
                var nouvelleEntite = FusionChampsHelper.CreerEtAppliquer(
                    typeEntite, changement.EnregistrementId, changement.Champs, changement.HorodatagesChamps);
                _registre.Ajouter(nouvelleEntite);
            }
            else if (entiteLocale is not null)
            {
                FusionChampsHelper.AppliquerChangement(entiteLocale, changement.Champs, changement.HorodatagesChamps);
            }
        }

        _contexte.ApplicationDistanteEnCours = true;
        try
        {
            await _contexte.SaveChangesAsync(ct);
        }
        finally
        {
            _contexte.ApplicationDistanteEnCours = false;
        }

        return new ResultatSynchronisation(envoyesAvecSucces, reponsePull.Changements.Count, conflits, reponsePull.NouveauCurseur);
    }
}
