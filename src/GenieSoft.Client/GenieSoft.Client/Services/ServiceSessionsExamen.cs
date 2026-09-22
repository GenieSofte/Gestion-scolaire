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

public sealed record SessionExamenApiDto(Guid Id, TypeExamenApi Type, Guid AnneeScolaireId, EtapeSessionExamenApi Etape);

public sealed record CandidatExamenApiDto(Guid Id, Guid EleveId, Guid ClasseId, ResultatExamenApi Resultat);

/// <summary>Corps de la requête POST /api/sessions-examen.</summary>
public sealed record CreerSessionExamenApiRequest(TypeExamenApi Type, Guid AnneeScolaireId, IReadOnlyList<Guid> ClasseIds);

/// <summary>Corps de la requête POST /api/sessions-examen/{id}/candidats/{candidatId}/resultat.</summary>
public sealed record EnregistrerResultatCandidatApiRequest(ResultatExamenApi Resultat);

/// <summary>Appelle les endpoints des sessions d'examens de l'Api GénieSoft.</summary>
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
}
