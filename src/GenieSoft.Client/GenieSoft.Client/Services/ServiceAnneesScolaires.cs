using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Une année scolaire telle que renvoyée par GET /api/annees-scolaires.</summary>
/// <param name="Rouverte">RAPPORT §218 : réouverture exceptionnelle en cours (« Refermer » proposé).</param>
public sealed record AnneeScolaireApiDto(Guid Id, string Libelle, DateTime DateDebut, DateTime DateFin, string Statut = "EnCours", bool Rouverte = false)
{
    /// <summary>Travail 12b : une année clôturée ne se modifie plus (le serveur refuse aussi, §178).</summary>
    public bool EstCloturee => Statut == "Cloturee";
}

/// <summary>Corps de la requête POST /api/annees-scolaires.</summary>
public sealed record CreerAnneeScolaireApiRequest(string Libelle, DateTime DateDebut, DateTime DateFin);

/// <summary>Corps de la requête PUT /api/annees-scolaires/{id}.</summary>
public sealed record ModifierAnneeScolaireApiRequest(string Libelle, DateTime DateDebut, DateTime DateFin);

/// <summary>Appelle les endpoints de gestion des années scolaires de l'Api GénieSchool.</summary>
public sealed class ServiceAnneesScolaires : ServiceApiBase, IAnneeScolaireRepository
{
    /// <summary>Liste les années scolaires de l'établissement du poste courant.</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<IReadOnlyList<AnneeScolaireApiDto>> ObtenirAnneesScolairesAsync(CancellationToken ct)
    {
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Get, "api/annees-scolaires");
        using var reponse = await Http.SendAsync(requete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<IReadOnlyList<AnneeScolaireApiDto>>(cancellationToken: ct) ?? [];
    }

    public async Task<Guid> CreerAnneeScolaireAsync(CreerAnneeScolaireApiRequest requete, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Post, "api/annees-scolaires");
        httpRequete.Content = JsonContent.Create(requete);
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<Guid>(cancellationToken: ct);
    }

    public async Task ModifierAnneeScolaireAsync(Guid anneeScolaireId, ModifierAnneeScolaireApiRequest requete, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Put, $"api/annees-scolaires/{anneeScolaireId}");
        httpRequete.Content = JsonContent.Create(requete);
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));
    }

    public async Task ArchiverAnneeScolaireAsync(Guid anneeScolaireId, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Delete, $"api/annees-scolaires/{anneeScolaireId}");
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));
    }

    /// <summary>Travail 12b : ouvrir, clôturer ou rouvrir une année. Le statut est décidé par le SERVEUR seul (§178) : l'action
    /// exige donc le réseau, puis la synchronisation ramène le nouveau statut sur le poste.</summary>
    /// <param name="action">"ouvrir", "cloturer" ou "rouvrir".</param>
    public async Task ChangerStatutAsync(Guid anneeScolaireId, string action, string? motif, CancellationToken ct, string? motDePasse = null)
    {
        if (action is not ("ouvrir" or "cloturer" or "rouvrir"))
            throw new ArgumentOutOfRangeException(nameof(action));
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Post, $"api/annees-scolaires/{anneeScolaireId}/{action}");
        if (action == "rouvrir")
            httpRequete.Content = JsonContent.Create(new { Motif = motif, MotDePasse = motDePasse });
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (reponse.StatusCode == System.Net.HttpStatusCode.NotFound)
            throw new AppelApiEchoueException(MessageIntrouvable(await reponse.Content.ReadAsStringAsync(ct)), 404);
        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));
    }

    public const string MessageServeurPasAJour =
        "Le serveur ne connaît pas encore cette action : il n'est pas à jour. Faites déployer la dernière version du serveur, puis réessayez.";

    public const string MessageAnneePasEncoreSurServeur =
        "Cette année n'est pas encore arrivée sur le serveur. Lancez une synchronisation, puis réessayez.";

    /// <summary>404 vide = la route n'existe pas (serveur ancien) ; 404 avec message = l'année n'est pas (encore) sur le serveur.</summary>
    public static string MessageIntrouvable(string corps) =>
        string.IsNullOrWhiteSpace(corps) ? MessageServeurPasAJour : MessageAnneePasEncoreSurServeur;
}
