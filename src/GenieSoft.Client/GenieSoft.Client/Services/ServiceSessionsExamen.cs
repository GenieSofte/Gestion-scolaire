using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Type d'examen national. L'ordre DOIT rester identique à
/// GenieSoft.Domain.Enums.TypeExamen (sérialisation Json numérique).</summary>
public enum TypeExamenApi
{
    Bepc,
    Baccalaureat,
    Cap,
    Bep,
    BacPro,
    Bts,
}

/// <summary>Étape du stepper d'une session d'examen. L'ordre DOIT rester
/// identique à GenieSoft.Domain.Enums.EtapeSessionExamen.</summary>
public enum EtapeSessionExamenApi
{
    ListeConstituee,
    Transmise,
    Convoques,
    ResultatsRecus,
}

/// <summary>Résultat d'un candidat. L'ordre DOIT rester identique à
/// GenieSoft.Domain.Enums.ResultatExamen.</summary>
public enum ResultatExamenApi
{
    EnAttente,
    Admis,
    Ajourne,
}

/// <summary>Libellés humains des types d'examen — centralisés ici pour que
/// ViewModels et XAML (via un converter) restent cohérents entre eux.</summary>
public static class LibellesTypeExamen
{
    public static string Pour(TypeExamenApi type) => type switch
    {
        TypeExamenApi.Bepc => "BEPC",
        TypeExamenApi.Baccalaureat => "Baccalauréat",
        TypeExamenApi.Cap => "CAP",
        TypeExamenApi.Bep => "BEP",
        TypeExamenApi.BacPro => "Bac Pro",
        TypeExamenApi.Bts => "BTS",
        _ => type.ToString(),
    };
}

/// <summary>Une option affichable dans un sélecteur "Examen national associé"
/// (modale "Modifier un niveau", Paramètres → Académique) — Valeur=null
/// représente "Aucun" (ce niveau ne prépare aucun examen national).</summary>
public sealed record OptionTypeExamen(TypeExamenApi? Valeur, string Libelle);

public static class OptionsTypeExamen
{
    public static IReadOnlyList<OptionTypeExamen> Toutes { get; } =
    [
        new(null, "Aucun"),
        new(TypeExamenApi.Bepc, LibellesTypeExamen.Pour(TypeExamenApi.Bepc)),
        new(TypeExamenApi.Baccalaureat, LibellesTypeExamen.Pour(TypeExamenApi.Baccalaureat)),
        new(TypeExamenApi.Cap, LibellesTypeExamen.Pour(TypeExamenApi.Cap)),
        new(TypeExamenApi.Bep, LibellesTypeExamen.Pour(TypeExamenApi.Bep)),
        new(TypeExamenApi.BacPro, LibellesTypeExamen.Pour(TypeExamenApi.BacPro)),
        new(TypeExamenApi.Bts, LibellesTypeExamen.Pour(TypeExamenApi.Bts)),
    ];
}

/// <summary>Une option affichable dans le filtre "Résultat" du registre des
/// candidats — Valeur=null représente "Tous les résultats".</summary>
public sealed record OptionResultatExamen(ResultatExamenApi? Valeur, string Libelle);

public static class OptionsResultatExamen
{
    public static IReadOnlyList<OptionResultatExamen> Toutes { get; } =
    [
        new(null, "Tous les résultats"),
        new(ResultatExamenApi.EnAttente, "En attente"),
        new(ResultatExamenApi.Admis, "Admis(e)"),
        new(ResultatExamenApi.Ajourne, "Ajourné(e)"),
    ];
}

public sealed record SessionExamenApiDto(Guid Id, TypeExamenApi Type, Guid AnneeScolaireId, EtapeSessionExamenApi Etape);

public sealed record CandidatExamenApiDto(Guid Id, Guid EleveId, Guid ClasseId, ResultatExamenApi Resultat);

/// <summary>Corps de la requête POST /api/sessions-examen.</summary>
public sealed record CreerSessionExamenApiRequest(TypeExamenApi Type, Guid AnneeScolaireId, IReadOnlyList<Guid> ClasseIds);

/// <summary>Corps de la requête POST /api/sessions-examen/{id}/candidats/{candidatId}/resultat.</summary>
public sealed record EnregistrerResultatCandidatApiRequest(ResultatExamenApi Resultat);

/// <summary>Corps de la requête POST /api/sessions-examen/{id}/classes (Point 12.2 de l'audit).</summary>
public sealed record AjouterClasseSessionExamenApiRequest(Guid ClasseId);

/// <summary>Un candidat détecté mais pas encore ajouté (Point 12.3 de l'audit).</summary>
public sealed record NouveauCandidatDetecteApiDto(Guid EleveId, Guid ClasseId);

/// <summary>Appelle les endpoints des sessions d'examens de l'Api GénieSchool.</summary>
public sealed class ServiceSessionsExamen : ServiceApiBase, ISessionExamenRepository
{
    public async Task<IReadOnlyList<SessionExamenApiDto>> ObtenirSessionsExamenAsync(CancellationToken ct)
    {
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Get, "api/sessions-examen");
        using var reponse = await Http.SendAsync(requete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<IReadOnlyList<SessionExamenApiDto>>(cancellationToken: ct) ?? [];
    }

    public async Task<IReadOnlyList<CandidatExamenApiDto>> ObtenirCandidatsAsync(Guid sessionId, CancellationToken ct)
    {
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Get, $"api/sessions-examen/{sessionId}/candidats");
        using var reponse = await Http.SendAsync(requete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<IReadOnlyList<CandidatExamenApiDto>>(cancellationToken: ct) ?? [];
    }

    public async Task<Guid> CreerSessionExamenAsync(CreerSessionExamenApiRequest requete, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Post, "api/sessions-examen");
        httpRequete.Content = JsonContent.Create(requete);
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<Guid>(cancellationToken: ct);
    }

    public async Task ExporterListeCandidatsAsync(Guid sessionId, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Post, $"api/sessions-examen/{sessionId}/exporter");
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));
    }

    public async Task MarquerCandidatsConvoquesAsync(Guid sessionId, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Post, $"api/sessions-examen/{sessionId}/convoquer");
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));
    }

    public async Task EnregistrerResultatCandidatAsync(Guid sessionId, Guid candidatId, ResultatExamenApi resultat, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Post, $"api/sessions-examen/{sessionId}/candidats/{candidatId}/resultat");
        httpRequete.Content = JsonContent.Create(new EnregistrerResultatCandidatApiRequest(resultat));
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));
    }

    public async Task AnnulerTransmissionAsync(Guid sessionId, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Post, $"api/sessions-examen/{sessionId}/annuler-transmission");
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));
    }

    public async Task AnnulerConvocationAsync(Guid sessionId, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Post, $"api/sessions-examen/{sessionId}/annuler-convocation");
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));
    }

    public async Task<int> AjouterClasseAsync(Guid sessionId, Guid classeId, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Post, $"api/sessions-examen/{sessionId}/classes");
        httpRequete.Content = JsonContent.Create(new AjouterClasseSessionExamenApiRequest(classeId));
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<int>(cancellationToken: ct);
    }

    public async Task<IReadOnlyList<NouveauCandidatDetecteApiDto>> ObtenirCandidatsDetectesAsync(Guid sessionId, CancellationToken ct)
    {
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Get, $"api/sessions-examen/{sessionId}/candidats-detectes");
        using var reponse = await Http.SendAsync(requete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<IReadOnlyList<NouveauCandidatDetecteApiDto>>(cancellationToken: ct) ?? [];
    }

    public async Task<int> AjouterCandidatsDetectesAsync(Guid sessionId, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Post, $"api/sessions-examen/{sessionId}/candidats-detectes/appliquer");
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<int>(cancellationToken: ct);
    }
}
