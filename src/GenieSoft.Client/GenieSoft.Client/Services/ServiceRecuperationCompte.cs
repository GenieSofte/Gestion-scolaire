using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;

namespace GenieSoft.Client.Services;

/// <summary>Mot de passe oublié : un administrateur choisit un nouveau mot de passe avec un de ses codes de secours. Uniquement en ligne
/// (le serveur seul connaît les codes) ; toutes les erreurs arrivent sous forme de <see cref="RecuperationCompteException"/> au message lisible.</summary>
public interface IServiceRecuperationCompte
{
    /// <returns>Le nombre de codes de secours encore utilisables.</returns>
    Task<int> RecupererAsync(string nomUtilisateur, string codeSecours, string nouveauMotDePasse, CancellationToken ct);
}

/// <summary>Échec de la récupération, avec un message à montrer tel quel. <see cref="SurLaSaisie"/> : vrai quand c'est la saisie qui est
/// refusée (identifiant/code, règles du mot de passe), faux pour un problème de réseau ou de serveur.</summary>
public sealed class RecuperationCompteException(string message, bool surLaSaisie) : Exception(message)
{
    public bool SurLaSaisie { get; } = surLaSaisie;
}

internal sealed record RequeteRecuperation(Guid EtablissementId, string NomUtilisateur, string CodeSecours, string NouveauMotDePasse);

internal sealed record ReponseRecuperation(int CodesRestants);

public sealed class ServiceRecuperationCompte : ServiceApiBase, IServiceRecuperationCompte
{
    public const string MessageHorsLigne =
        "Cette opération nécessite une connexion Internet. Vérifiez la connexion du poste, puis réessayez.";

    private readonly IReadOnlyList<TimeSpan> _delaisReveilServeur;

    public ServiceRecuperationCompte() : this(DelaisReveilServeurParDefaut)
    {
    }

    public ServiceRecuperationCompte(IReadOnlyList<TimeSpan> delaisReveilServeur) => _delaisReveilServeur = delaisReveilServeur;

    public async Task<int> RecupererAsync(string nomUtilisateur, string codeSecours, string nouveauMotDePasse, CancellationToken ct)
    {
        var requete = new RequeteRecuperation(ConfigurationClient.Actuelle.EtablissementId, nomUtilisateur, codeSecours, nouveauMotDePasse);

        HttpResponseMessage reponse;
        try
        {
            reponse = await EnvoyerEnAttendantLeReveilAsync(() => Http.PostAsJsonAsync("api/auth/recuperation", requete, ct), _delaisReveilServeur, ct);
        }
        catch (HttpRequestException)
        {
            throw new RecuperationCompteException(MessageHorsLigne, surLaSaisie: false);
        }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested)
        {
            throw new RecuperationCompteException(ServiceAuthentification.MessageServeurTropLent, surLaSaisie: false);
        }

        using (reponse)
        {
            if ((int)reponse.StatusCode >= 500)
                throw new RecuperationCompteException(ServiceAuthentification.MessageServeurIndisponible, surLaSaisie: false);

            if (reponse.StatusCode == HttpStatusCode.TooManyRequests)
                throw new RecuperationCompteException(ServiceAuthentification.MessageTropDeTentatives, surLaSaisie: false);

            if (!reponse.IsSuccessStatusCode)
            {
                var message = await LireMessageServeurAsync(reponse, ct) ?? "La demande a été refusée par le serveur. Réessayez.";
                throw new RecuperationCompteException(message, surLaSaisie: reponse.StatusCode == HttpStatusCode.BadRequest);
            }

            try
            {
                var resultat = await reponse.Content.ReadFromJsonAsync<ReponseRecuperation>(cancellationToken: ct);
                return resultat?.CodesRestants ?? 0;
            }
            catch (Exception e) when (e is System.Text.Json.JsonException or NotSupportedException)
            {
                // Portail captif ou proxy : ce n'est pas notre serveur qui a répondu.
                throw new RecuperationCompteException(ServiceAuthentification.MessageServeurIndisponible, surLaSaisie: false);
            }
        }
    }

    /// <summary>Le message JSON de l'Api ({"erreur": "…"}) ; null s'il n'y en a pas (corps vide ou non-JSON).</summary>
    private static async Task<string?> LireMessageServeurAsync(HttpResponseMessage reponse, CancellationToken ct)
    {
        try
        {
            var erreur = await reponse.Content.ReadFromJsonAsync<ReponseErreur>(cancellationToken: ct);
            return string.IsNullOrWhiteSpace(erreur?.Erreur) ? null : erreur.Erreur;
        }
        catch (Exception e) when (e is System.Text.Json.JsonException or NotSupportedException)
        {
            return null;
        }
    }
}
