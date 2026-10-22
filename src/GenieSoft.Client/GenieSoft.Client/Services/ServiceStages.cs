using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Un stage tel que renvoyé par GET /api/stages.</summary>
public sealed record StageApiDto(
    Guid Id, Guid EleveId, Guid ClasseId, Guid AnneeScolaireId, string NomEntreprise, string? AdresseEntreprise,
    string ThemeStage, Guid EnseignantTuteurId, string NomMaitreStage, string? TelephoneMaitreStage, string? EmailMaitreStage,
    DateTime DateDebut, DateTime DateFin, decimal? NoteFinale, decimal NoteSur, string? Appreciation,
    bool EstSupprime = false);

/// <summary>Corps de la requête POST /api/stages.</summary>
public sealed record CreerStageApiRequest(
    Guid EleveId, Guid ClasseId, Guid AnneeScolaireId, string NomEntreprise, string? AdresseEntreprise, string ThemeStage,
    Guid EnseignantTuteurId, string NomMaitreStage, string? TelephoneMaitreStage, string? EmailMaitreStage,
    DateTime DateDebut, DateTime DateFin);

/// <summary>Corps de la requête PUT /api/stages/{id}. L'élève, la classe et
/// l'année scolaire n'en font pas partie : attributs structurels, pas
/// descriptifs (Stage.Modifier() côté domaine ne les prend pas non plus en
/// paramètre).</summary>
public sealed record ModifierStageApiRequest(
    string NomEntreprise, string? AdresseEntreprise, string ThemeStage, Guid EnseignantTuteurId,
    string NomMaitreStage, string? TelephoneMaitreStage, string? EmailMaitreStage,
    DateTime DateDebut, DateTime DateFin, decimal? NoteFinale, string? Appreciation);

/// <summary>Appelle les endpoints de gestion des stages de l'Api GénieSchool.</summary>
public sealed class ServiceStages : ServiceApiBase, IStageRepository
{
    public async Task<IReadOnlyList<StageApiDto>> ObtenirStagesAsync(Guid? eleveId, Guid? classeId, Guid? anneeScolaireId, CancellationToken ct)
    {
        var parametres = new List<string>();
        if (eleveId is { } idEleve) parametres.Add($"eleveId={idEleve}");
        if (classeId is { } idClasse) parametres.Add($"classeId={idClasse}");
        if (anneeScolaireId is { } idAnnee) parametres.Add($"anneeScolaireId={idAnnee}");
        var chemin = parametres.Count > 0 ? $"api/stages?{string.Join('&', parametres)}" : "api/stages";
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Get, chemin);
        using var reponse = await Http.SendAsync(requete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<IReadOnlyList<StageApiDto>>(cancellationToken: ct) ?? [];
    }

    public async Task<Guid> CreerStageAsync(CreerStageApiRequest requete, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Post, "api/stages");
        httpRequete.Content = JsonContent.Create(requete);
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<Guid>(cancellationToken: ct);
    }

    public async Task ModifierStageAsync(Guid stageId, ModifierStageApiRequest requete, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Put, $"api/stages/{stageId}");
        httpRequete.Content = JsonContent.Create(requete);
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));
    }

    public async Task ArchiverStageAsync(Guid stageId, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Delete, $"api/stages/{stageId}");
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));
    }

    public async Task ReactiverStageAsync(Guid stageId, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Post, $"api/stages/{stageId}/reactiver");
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));
    }
}
