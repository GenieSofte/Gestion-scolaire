using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;

namespace GenieSoft.Client.Services;

/// <summary>Levée quand l'Api refuse la connexion (identifiants invalides, compte verrouillé/désactivé, etc.).</summary>
public class ConnexionEchoueeException(string message) : Exception(message);

/// <summary>Levée spécifiquement quand le serveur est injoignable (pas un
/// rejet applicatif) — permet à ConnexionViewModel de ne tenter le repli
/// local (ServiceAuthLocale) que dans ce cas précis, jamais sur un rejet
/// explicite d'identifiants.</summary>
public sealed class ConnexionReseauIndisponibleException(string message) : ConnexionEchoueeException(message);

/// <summary>Levée spécifiquement quand l'Api refuse la connexion parce que
/// l'établissement est suspendu (403, message préfixé "Établissement suspendu").</summary>
public sealed class EtablissementSuspenduException(string message) : ConnexionEchoueeException(message);

/// <summary>Corps de la requête POST /api/auth/login (voir backend/README.md, section Authentification).</summary>
internal sealed record RequeteConnexion(string NomUtilisateur, string MotDePasse, Guid EtablissementId);

/// <summary>Corps de la réponse 200 de POST /api/auth/login.</summary>
internal sealed record ReponseConnexion(string Token, Guid UtilisateurId, string NomComplet, IReadOnlyList<string> Permissions, bool DoitChangerMotDePasse = false, string? RoleNom = null,
    DateTime? ReinitialiseParSupportLe = null, bool EstEnseignant = false);

/// <summary>Corps d'une réponse d'erreur de l'Api (voir backend/README.md, section Conventions transverses).</summary>
internal sealed record ReponseErreur(string Erreur);

/// <summary>Appelle l'endpoint d'authentification de l'Api GénieSchool et ouvre la session utilisateur.</summary>
public sealed class ServiceAuthentification : ServiceApiBase, IServiceAuthentification
{
    /// <summary>Le serveur répond mais ne sait pas servir la connexion : page d'erreur HTML d'un hébergeur qui redémarre
    /// ou se réveille (502/503), serveur en panne (5xx), ou réponse qui n'est pas du JSON. Ce n'est pas un refus
    /// d'identifiants : la cause est côté serveur, et l'utilisateur doit le savoir.</summary>
    public const string MessageServeurIndisponible =
        "Le serveur est momentanément indisponible. Patientez une ou deux minutes puis réessayez ; si le problème persiste, contactez le support.";

    public const string MessageServeurTropLent =
        "Le serveur met trop de temps à répondre. Patientez une minute puis réessayez ; si le problème persiste, contactez le support.";

    public const string MessageTropDeTentatives =
        "Trop de tentatives de connexion en peu de temps. Patientez un instant avant de réessayer.";

    private readonly IReadOnlyList<TimeSpan> _delaisReveilServeur;

    /// <summary>Sans ces réessais (2026-10-24), un serveur endormi faisait échouer le premier essai : le poste se repliait sur sa base
    /// locale — vide sur un poste neuf — et affichait « mot de passe incorrect ».</summary>
    public ServiceAuthentification() : this(DelaisReveilServeurParDefaut)
    {
    }

    /// <param name="delaisReveilServeur">Attente avant chaque nouvel essai (un essai de plus que d'attentes) ; vide : aucun réessai.</param>
    public ServiceAuthentification(IReadOnlyList<TimeSpan> delaisReveilServeur) => _delaisReveilServeur = delaisReveilServeur;

    /// <summary>
    /// Authentifie l'utilisateur auprès de l'établissement de ce poste et
    /// ouvre <see cref="SessionUtilisateur"/> en cas de succès.
    /// </summary>
    /// <param name="nomUtilisateur">Nom d'utilisateur saisi.</param>
    /// <param name="motDePasse">Mot de passe saisi.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="ConnexionEchoueeException">Identifiants invalides, compte verrouillé/désactivé, ou toute autre erreur renvoyée par l'Api.</exception>
    public async Task SeConnecterAsync(string nomUtilisateur, string motDePasse, CancellationToken ct)
    {
        var requete = new RequeteConnexion(nomUtilisateur, motDePasse, ConfigurationClient.Actuelle.EtablissementId);

        HttpResponseMessage reponse;
        try
        {
            reponse = await EnvoyerEnAttendantLeReveilAsync(() => Http.PostAsJsonAsync("api/auth/login", requete, ct), _delaisReveilServeur, ct);
        }
        catch (HttpRequestException)
        {
            throw new ConnexionReseauIndisponibleException("Impossible de joindre le serveur. Si ce poste a bien internet, le serveur est peut-être en train de démarrer : réessayez dans une ou deux minutes.");
        }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested)
        {
            // Délai d'attente de HttpClient dépassé (et non annulation demandée par l'appelant) : serveur très lent, par
            // exemple un hébergeur gratuit qui se réveille. Auparavant non intercepté : l'application s'arrêtait.
            throw new ConnexionReseauIndisponibleException(MessageServeurTropLent);
        }

        if (!reponse.IsSuccessStatusCode)
        {
            // Une erreur 5xx vient du serveur ou de l'hébergeur (souvent une page HTML), jamais d'un refus d'identifiants :
            // même traitement qu'un serveur injoignable — le repli local reste possible, et le message dit la vraie cause.
            if ((int)reponse.StatusCode >= 500)
            {
                throw new ConnexionReseauIndisponibleException(MessageServeurIndisponible);
            }

            if (reponse.StatusCode == (System.Net.HttpStatusCode)429)
            {
                throw new ConnexionEchoueeException(MessageTropDeTentatives);
            }

            var message = await LireMessageErreurJsonAsync(reponse, ct) ?? "Connexion refusée par le serveur.";
            if (reponse.StatusCode == System.Net.HttpStatusCode.Forbidden
                && message.StartsWith("Établissement suspendu", StringComparison.Ordinal))
            {
                throw new EtablissementSuspenduException(message);
            }
            throw new ConnexionEchoueeException(message);
        }

        ReponseConnexion? resultat;
        try
        {
            resultat = await reponse.Content.ReadFromJsonAsync<ReponseConnexion>(cancellationToken: ct);
        }
        catch (Exception e) when (e is System.Text.Json.JsonException or NotSupportedException)
        {
            // « Succès » dont le corps n'est pas du JSON (portail captif, proxy intermédiaire…) : ce n'est pas notre API.
            throw new ConnexionReseauIndisponibleException(MessageServeurIndisponible);
        }

        if (resultat is null)
        {
            throw new ConnexionEchoueeException("Réponse du serveur invalide.");
        }

        SessionUtilisateur.Ouvrir(resultat.Token, resultat.UtilisateurId, resultat.NomComplet, resultat.Permissions, resultat.DoitChangerMotDePasse, resultat.RoleNom,
            resultat.ReinitialiseParSupportLe, resultat.EstEnseignant);

        // Best-effort : la connexion en ligne a déjà réussi (SessionUtilisateur
        // est déjà ouvert juste au-dessus) — un échec d'écriture du cache local
        // (disque plein, dossier en lecture seule…) ne doit jamais transformer
        // une connexion réussie en échec signalé à l'utilisateur. Sans ce
        // cache, la synchronisation en tâche de fond restera simplement
        // inactive jusqu'à la prochaine connexion en ligne réussie — dégradé,
        // pas bloquant.
        try
        {
            await using var contexteLocal = GenieSoft.Client.Data.GenieSoftLocalDbContext.OuvrirBaseParDefaut();
            await new GenieSoft.Client.Data.GestionnaireSessionLocale(contexteLocal)
                .EnregistrerAsync(resultat.Token, ConfigurationClient.Actuelle.EtablissementId, resultat.UtilisateurId, ct);
        }
        catch (Exception) when (ct.IsCancellationRequested is false)
        {
        }
    }

    /// <summary>Lit le message d'une réponse d'erreur de l'Api. Renvoie null si le corps est vide ou n'est pas du JSON (un
    /// 401/403 émis par le pipeline d'authentification, ou une page d'erreur d'hébergeur) : tenter de le désérialiser levait
    /// une exception non interceptée qui arrêtait l'application, au lieu d'un message.</summary>
    private static async Task<string?> LireMessageErreurJsonAsync(HttpResponseMessage reponse, CancellationToken ct)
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
