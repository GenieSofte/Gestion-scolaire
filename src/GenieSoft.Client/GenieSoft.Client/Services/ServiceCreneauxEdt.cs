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
    int JourSemaine, TimeSpan HeureDebut, TimeSpan HeureFin, string? Salle, Guid? PeriodeEdtId = null);

/// <summary>Corps de la requête POST /api/creneaux-edt. Mêmes règles de
/// JourSemaine que <see cref="CreneauEdtApiDto"/> (1 à 7, lundi=1).</summary>
public sealed record CreerCreneauApiRequest(
    Guid ClasseId, Guid MatiereId, Guid EnseignantId, Guid AnneeScolaireId,
    int JourSemaine, TimeSpan HeureDebut, TimeSpan HeureFin, string? Salle, Guid? PeriodeEdtId = null);

/// <summary>Corps de la requête PUT /api/creneaux-edt/{id}. La classe n'en
/// fait pas partie : attribut structurel, pas descriptif (même convention
/// que ModifierClasseApiRequest côté Classe) — CreneauEdt.Modifier() côté
/// domaine ne prend d'ailleurs pas ClasseId en paramètre.</summary>
public sealed record ModifierCreneauApiRequest(
    Guid MatiereId, Guid EnseignantId, int JourSemaine, TimeSpan HeureDebut, TimeSpan HeureFin, string? Salle);

/// <summary>Appelle les endpoints des créneaux d'emploi du temps de l'Api GénieSchool.</summary>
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

    /// <summary>Crée un nouveau créneau dans l'emploi du temps.</summary>
    /// <param name="requete">Les données du créneau à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'identifiant du créneau créé.</returns>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<Guid> CreerCreneauAsync(CreerCreneauApiRequest requete, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Post, "api/creneaux-edt");
        httpRequete.Content = JsonContent.Create(requete);
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<Guid>(cancellationToken: ct);
    }

    /// <summary>Modifie un créneau existant (matière, enseignant, horaire, salle).</summary>
    /// <param name="creneauId">Identifiant du créneau à modifier.</param>
    /// <param name="requete">Les nouvelles données du créneau.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task ModifierCreneauAsync(Guid creneauId, ModifierCreneauApiRequest requete, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Put, $"api/creneaux-edt/{creneauId}");
        httpRequete.Content = JsonContent.Create(requete);
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));
    }

    /// <summary>Archive (supprime logiquement) un créneau existant.</summary>
    /// <param name="creneauId">Identifiant du créneau à archiver.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task ArchiverCreneauAsync(Guid creneauId, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Delete, $"api/creneaux-edt/{creneauId}");
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));
    }
}
