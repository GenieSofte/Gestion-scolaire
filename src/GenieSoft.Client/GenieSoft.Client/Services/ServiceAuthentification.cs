using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;

namespace GenieSoft.Client.Services;

/// <summary>Levée quand l'Api refuse la connexion (identifiants invalides, compte verrouillé/désactivé, etc.).</summary>
public sealed class ConnexionEchoueeException(string message) : Exception(message);

/// <summary>Corps de la requête POST /api/auth/login (voir backend/README.md, section Authentification).</summary>
internal sealed record RequeteConnexion(string NomUtilisateur, string MotDePasse, Guid EtablissementId);

/// <summary>Corps de la réponse 200 de POST /api/auth/login.</summary>
internal sealed record ReponseConnexion(string Token, Guid UtilisateurId, string NomComplet, IReadOnlyList<string> Permissions);

/// <summary>Corps d'une réponse d'erreur de l'Api (voir backend/README.md, section Conventions transverses).</summary>
internal sealed record ReponseErreur(string Erreur);

/// <summary>Appelle l'endpoint d'authentification de l'Api GénieSoft et ouvre la session utilisateur.</summary>
public sealed class ServiceAuthentification : ServiceApiBase, IServiceAuthentification
{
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
            reponse = await Http.PostAsJsonAsync("api/auth/login", requete, ct);
        }
        catch (HttpRequestException)
        {
            throw new ConnexionEchoueeException("Impossible de joindre le serveur. Vérifiez votre connexion.");
        }

        if (!reponse.IsSuccessStatusCode)
        {
            var erreur = await reponse.Content.ReadFromJsonAsync<ReponseErreur>(cancellationToken: ct);
            throw new ConnexionEchoueeException(erreur?.Erreur ?? "Connexion refusée par le serveur.");
        }

        var resultat = await reponse.Content.ReadFromJsonAsync<ReponseConnexion>(cancellationToken: ct)
            ?? throw new ConnexionEchoueeException("Réponse du serveur invalide.");

        SessionUtilisateur.Ouvrir(resultat.Token, resultat.UtilisateurId, resultat.NomComplet, resultat.Permissions);
    }
}
