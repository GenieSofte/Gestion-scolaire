using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Un élève tel que renvoyé par GET /api/eleves (voir backend/README.md, section Élèves).
/// Sexe/DateNaissance sont optionnels en fin de liste (défaut null) pour ne
/// pas casser les nombreux sites d'appel positionnels existants — restitués
/// depuis le 2026-09-20 (débloque Statistiques : Sexe/DateNaissance étaient
/// déjà capturés à la création mais jamais relus).</summary>
public sealed record EleveApiDto(
    Guid Id, string? NumeroMatricule, string Prenom, string Nom, Guid StatutEleveId, bool Actif,
    string? Sexe = null, DateTime? DateNaissance = null,
    string? LieuNaissance = null, string? EtablissementPrecedent = null, string? PhotoNomFichier = null,
    string? Adresse = null)
{
    /// <summary>« Prénom Nom (matricule) », sans parenthèses vides pour un élève sans matricule (RAPPORT.md §221).</summary>
    public string NomEtMatricule => string.IsNullOrWhiteSpace(NumeroMatricule) ? $"{Prenom} {Nom}" : $"{Prenom} {Nom} ({NumeroMatricule})";

    /// <summary>Le matricule à afficher : « — » quand l'élève n'en a pas.</summary>
    public string MatriculeAffiche => string.IsNullOrWhiteSpace(NumeroMatricule) ? "—" : NumeroMatricule;
}

/// <summary>Corps de la requête POST /api/eleves (voir backend/README.md, section Élèves).</summary>
public sealed record CreerEleveApiRequest(
    string? NumeroMatricule, string Prenom, string Nom, DateTime DateNaissance, Guid StatutEleveId, string? Sexe,
    string? LieuNaissance = null, string? EtablissementPrecedent = null, string? PhotoNomFichier = null,
    string? Adresse = null);

/// <summary>Corps de la requête POST /api/eleves/{id}/changer-statut.</summary>
public sealed record ChangerStatutEleveApiRequest(Guid NouveauStatutId);

/// <summary>Corps de la requête PUT /api/eleves/{id}. LieuNaissance/
/// EtablissementPrecedent/PhotoNomFichier ajoutés le 2026-10-02 (RAPPORT.md
/// §39.16) : capturés une seule fois à la création jusqu'alors, jamais
/// corrigeables depuis la modale "Modifier l'élève". Adresse ajoutée le 2026-10-15 (RAPPORT.md §106).
/// Matricule (§221) : pris en compte seulement si <paramref name="ModifierMatricule"/> est vrai — un appel qui n'en parle pas ne l'efface jamais.</summary>
public sealed record ModifierEleveApiRequest(
    string Prenom, string Nom, DateTime DateNaissance, string? Sexe,
    string? LieuNaissance = null, string? EtablissementPrecedent = null, string? PhotoNomFichier = null,
    string? Adresse = null, bool ModifierMatricule = false, string? NumeroMatricule = null);

/// <summary>Appelle les endpoints de gestion des élèves de l'Api GénieSchool.</summary>
public sealed class ServiceEleves : ServiceApiBase, IEleveRepository
{
    /// <summary>Liste les élèves de l'établissement du poste courant.</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête (ex. session expirée).</exception>
    public async Task<IReadOnlyList<EleveApiDto>> ObtenirElevesAsync(CancellationToken ct)
    {
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Get, "api/eleves");
        using var reponse = await Http.SendAsync(requete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<IReadOnlyList<EleveApiDto>>(cancellationToken: ct) ?? [];
    }

    /// <summary>Enregistre un nouvel élève dans l'établissement du poste courant.</summary>
    /// <param name="requete">Les données de l'élève à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'identifiant de l'élève créé.</returns>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<Guid> CreerEleveAsync(CreerEleveApiRequest requete, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Post, "api/eleves");
        httpRequete.Content = JsonContent.Create(requete);
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<Guid>(cancellationToken: ct);
    }

    /// <summary>Change le statut d'un élève de l'établissement du poste courant.</summary>
    /// <param name="eleveId">Identifiant de l'élève.</param>
    /// <param name="nouveauStatutId">Identifiant du nouveau statut.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task ChangerStatutAsync(Guid eleveId, Guid nouveauStatutId, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Post, $"api/eleves/{eleveId}/changer-statut");
        httpRequete.Content = JsonContent.Create(new ChangerStatutEleveApiRequest(nouveauStatutId));
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));
    }

    /// <summary>Modifie l'identité (Prénom/Nom/Date de naissance/Sexe) d'un élève de l'établissement du poste courant.</summary>
    /// <param name="eleveId">Identifiant de l'élève.</param>
    /// <param name="requete">Les nouvelles données de l'élève.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task ModifierEleveAsync(Guid eleveId, ModifierEleveApiRequest requete, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Put, $"api/eleves/{eleveId}");
        httpRequete.Content = JsonContent.Create(requete);
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));
    }
}
