using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;

namespace GenieSoft.Client.Services;

/// <summary>
/// Lance un cycle de synchronisation immédiatement, puis un cycle par
/// intervalle tant que le service tourne. Chaque cycle ouvre son PROPRE
/// GenieSoftLocalDbContext (jamais celui de l'UI) pour ne jamais entrer en
/// collision avec ApplicationDistanteEnCours pendant qu'un ViewModel écrit
/// dans son propre contexte — les deux contextes pointent vers le même
/// fichier SQLite, dont le fournisseur gère nativement la concurrence
/// multi-connexions. Un cycle qui échoue (réseau indisponible, absence de
/// jeton en cache) ne fait jamais planter l'application : il est
/// simplement ignoré, le cycle suivant réessaiera.
/// </summary>
public sealed class ServiceSynchronisationArrierePlan
{
    private readonly TimeSpan _intervalle;
    private readonly Guid _appareilId;
    private CancellationTokenSource? _cts;
    private Task? _boucle;
    private long _curseurActuel;

    public ServiceSynchronisationArrierePlan(TimeSpan intervalle)
    {
        _intervalle = intervalle;
        _appareilId = GestionnaireAppareil.ObtenirOuGenererId(AppContext.BaseDirectory);
    }

    public void Demarrer()
    {
        if (_cts is not null)
        {
            return;
        }

        _cts = new CancellationTokenSource();
        _boucle = ExecuterBoucleAsync(_cts.Token);
    }

    public void Arreter()
    {
        _cts?.Cancel();
        _cts?.Dispose();
        _cts = null;
        _boucle = null;
    }

    private async Task ExecuterBoucleAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            await ExecuterUnCycleAsync(ct);

            try
            {
                await Task.Delay(_intervalle, ct);
            }
            catch (TaskCanceledException)
            {
                return;
            }
        }
    }

    private async Task ExecuterUnCycleAsync(CancellationToken ct)
    {
        try
        {
            await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
            var session = await new GestionnaireSessionLocale(contexte).ObtenirAsync(ct);

            if (session is null || session.DateExpiration <= DateTime.UtcNow)
            {
                return;
            }

            using var client = new HttpClient { BaseAddress = new Uri(ConfigurationClient.Actuelle.ApiBaseUrl) };
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.Jeton);

            var moteur = new MoteurSynchronisation(contexte);
            var resultat = await moteur.SynchroniserAsync(_appareilId, client, _curseurActuel, ct);
            _curseurActuel = resultat.NouveauCurseur;
            EtatSynchronisation.EnregistrerReussite(DateTime.UtcNow);
        }
        catch (Exception) when (ct.IsCancellationRequested is false)
        {
            // Un cycle qui échoue (réseau, serveur indisponible, jeton
            // expiré entre l'instant de la lecture et l'appel) ne doit
            // jamais faire planter l'application — le prochain cycle
            // réessaiera. Voir la doc de classe. EtatSynchronisation ne
            // stocke jamais le détail de l'exception, seulement le binaire.
            EtatSynchronisation.EnregistrerEchec();
        }
    }
}
