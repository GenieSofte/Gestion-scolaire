using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Un créneau de l'emploi du temps tel que renvoyé par
/// GET /api/creneaux-edt (voir GenieSoft.Domain.Entities.CreneauEdt).
/// JourSemaine : 1 à 7 (CreerCreneauValidator/ModifierCreneauValidator,
/// InclusiveBetween(1, 7)), lundi=1 — le commentaire XML de
/// CreneauxEdtController ("0=lundi, 6=dimanche") ne correspond pas à cette
/// plage validée côté serveur, pas reproduit ici.</summary>
public sealed record CreneauEdtApiDto(
    Guid Id, Guid ClasseId, Guid MatiereId, Guid EnseignantId, Guid AnneeScolaireId,
    int JourSemaine, TimeSpan HeureDebut, TimeSpan HeureFin, string? Salle);

/// <summary>Appelle les endpoints de lecture des créneaux d'emploi du temps de l'Api GénieSoft.</summary>
public sealed class ServiceCreneauxEdt : ServiceApiBase, ICreneauEdtRepository
{
    /// <summary>Liste les créneaux de l'établissement du poste courant, filtrés par classe et/ou enseignant si précisés.</summary>
    /// <param name="classeId">Identifiant de la classe pour filtrer (optionnel).</param>
    /// <param name="enseignantId">Identifiant de l'enseignant pour filtrer (optionnel).</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<IReadOnlyList<CreneauEdtApiDto>> ObtenirCreneauxAsync(Guid? classeId, Guid? enseignantId, CancellationToken ct)
    {
        var parametres = new List<string>();
        if (classeId is { } idClasse) parametres.Add($"classeId={idClasse}");
        if (enseignantId is { } idEnseignant) parametres.Add($"enseignantId={idEnseignant}");
        var chemin = parametres.Count > 0 ? $"api/creneaux-edt?{string.Join('&', parametres)}" : "api/creneaux-edt";
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Get, chemin);
        using var reponse = await Http.SendAsync(requete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<IReadOnlyList<CreneauEdtApiDto>>(cancellationToken: ct) ?? [];
    }
}
