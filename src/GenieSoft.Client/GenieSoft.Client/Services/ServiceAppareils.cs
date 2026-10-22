using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Un appareil (poste de synchronisation hors-ligne) tel que renvoyé par GET /api/appareils.
/// Les quatre derniers champs (RAPPORT.md §102, lot 1B) sont renseignés par la lecture locale ; ils sont optionnels pour que le contrat HTTP et les doublures de test restent valides.</summary>
/// <param name="StatutLicence">Statut de licence lu dans la copie locale de la table appareil (gérée par le serveur), ou null quand cette copie est incomplète : mieux vaut ne
/// rien afficher qu'un statut faux (une ligne reconstruite par la synchronisation sans ses champs de licence se lirait « en attente »).</param>
/// <param name="DateDebutAttente">Début du délai de grâce, pour un poste en attente de validation.</param>
/// <param name="CopieDetectee">Vrai si une seconde empreinte matérielle (une copie du poste) est connue pour cet appareil.</param>
/// <param name="EstCePoste">Vrai pour l'appareil sur lequel l'application tourne.</param>
public sealed record AppareilApiDto(
    Guid Id, string NomAppareil, string TypeAppareil, DateTime? DerniereSync,
    GenieSoft.Domain.Enums.StatutLicenceAppareil? StatutLicence = null, DateTime? DateDebutAttente = null, bool CopieDetectee = false, bool EstCePoste = false);

/// <summary>Appelle les endpoints de lecture des appareils de l'Api GénieSchool.</summary>
public sealed class ServiceAppareils : ServiceApiBase, IAppareilRepository
{
    public async Task<IReadOnlyList<AppareilApiDto>> ObtenirAppareilsAsync(CancellationToken ct)
    {
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Get, "api/appareils");
        using var reponse = await Http.SendAsync(requete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<IReadOnlyList<AppareilApiDto>>(cancellationToken: ct) ?? [];
    }
}
