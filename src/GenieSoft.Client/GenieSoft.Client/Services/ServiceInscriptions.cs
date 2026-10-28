using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

public enum TypeInscriptionApi
{
    Nouvelle,
    Reinscription,
    Transfert,
}

public enum StatutInscriptionApi
{
    Provisoire,
    Definitive,
}

/// <summary>Une inscription telle que renvoyée par GET /api/inscriptions (voir backend/README.md, section Inscriptions).
/// DateCreation (trainante, défaut null) porte la date réelle d'inscription — jamais restituée par l'Api HTTP
/// aujourd'hui (EleveDto/InscriptionDto d'Application ne l'exposent pas), seul ServiceInscriptionsLocal la peuple
/// depuis Inscription.DateCreation (EntiteBase) : suffisant puisque le client tourne toujours en local-first
/// (voir EnregistrementServices), mais à signaler à Sidikou si un jour le chemin HTTP redevient actif.</summary>
public sealed record InscriptionApiDto(
    Guid Id, Guid EleveId, Guid AnneeScolaireId, Guid ClasseId,
    TypeInscriptionApi TypeInscription, StatutInscriptionApi StatutInscription, DateTime? DateCreation = null);

/// <summary>Corps de la requête POST /api/inscriptions (voir backend/README.md, section Inscriptions). <paramref name="ForcerDepassementCapacite"/> :
/// inscrire malgré une classe complète, réservé à l'administrateur (RAPPORT.md §136) ; lu par le poste seulement.</summary>
public sealed record CreerInscriptionApiRequest(
    Guid EleveId, Guid AnneeScolaireId, Guid ClasseId, TypeInscriptionApi TypeInscription, bool ForcerDepassementCapacite = false);

/// <summary>Appelle les endpoints de gestion des inscriptions de l'Api GénieSchool.</summary>
public sealed class ServiceInscriptions : ServiceApiBase, IInscriptionRepository
{
    /// <summary>Liste les inscriptions de l'établissement du poste courant.</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<IReadOnlyList<InscriptionApiDto>> ObtenirInscriptionsAsync(CancellationToken ct)
    {
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Get, "api/inscriptions");
        using var reponse = await Http.SendAsync(requete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<IReadOnlyList<InscriptionApiDto>>(cancellationToken: ct) ?? [];
    }

    /// <summary>Inscrit un élève dans une classe pour une année scolaire donnée.</summary>
    /// <param name="requete">Les données de l'inscription à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'identifiant de l'inscription créée.</returns>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<Guid> CreerInscriptionAsync(CreerInscriptionApiRequest requete, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Post, "api/inscriptions");
        httpRequete.Content = JsonContent.Create(requete);
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<Guid>(cancellationToken: ct);
    }
}
