using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Secteur d'un établissement. L'ordre DOIT rester identique à
/// GenieSoft.Domain.Enums.Secteur (sérialisation Json numérique).</summary>
public enum SecteurApi
{
    Public,
    Prive,
}

/// <summary>L'identité de l'établissement telle que renvoyée par GET /api/etablissement.
/// <see cref="Secteur"/> n'est jamais modifiable après la création de l'établissement.
/// Les 5 derniers champs (paramètres académiques) ont été ajoutés le
/// 2026-09-21 (refonte Paramètres, onglet Académique).</summary>
public sealed record EtablissementApiDto(
    Guid Id, string Nom, SecteurApi Secteur, string? Ville, string? Region, string? Telephone, string? Email,
    string? LogoUrl, string? NomSignataire, string? FonctionSignataire, string? NumeroAgrement,
    decimal SeuilMoyennePassage, int DelaiJustificationAbsenceJours, int CapaciteMaxClasse,
    bool BlocageBulletinSiImpaye, bool GenerationMatriculeAutomatique,
    // Copie de la fiche du pays (lecture seule ici) et mentions officielles de l'école (RAPPORT.md §127.10).
    string? NomPays = null, IReadOnlyList<string>? RegionsPays = null, string? CouleursDrapeau = null,
    string? LibelleDirectionRegionalePays = null, string? IntituleEtat = null, string? DeviseNationale = null,
    string? MinistereGeneral = null, string? MinistereProfessionnel = null, string? DirectionRegionale = null,
    // Couleur d'accent de la carte scolaire, l'une des six teintes de CouleursCarteScolaire (RAPPORT.md §127.6-B).
    string? CouleurCarte = null,
    // Signature et cachet numériques sur la carte, ou zone vide à signer à la main (RAPPORT.md §127.5, lot 4).
    bool SignatureNumeriqueCarte = false,
    // Clé du code de contrôle des cartes (RAPPORT.md §127.7, lot 6) : jamais affichée ; null tant que le poste ne l'a pas reçue du serveur.
    string? CleVerificationCarte = null,
    // Note de conduite donnée d'office à chaque élève (spec 2026-11-06) ; null : la conduite se note par des évaluations.
    decimal? NoteConduiteParDefaut = null,
    // Coefficient de cette conduite dans la moyenne générale ; null = 1.
    decimal? CoefficientConduite = null,
    // Logo de la carte dans l'en-tête (vrai) ou en filigrane (faux, par défaut ; RAPPORT.md §208).
    bool LogoCarteEnTete = false,
    // Code de l'école dans le lien du QR des cartes (« B7Q4 », RAPPORT.md §231), donné par le serveur ; null tant que le poste ne l'a pas reçu.
    string? CodeEcoleCarte = null);

/// <summary>Corps de la requête PUT /api/etablissement/identite. Sans <paramref name="Mentions"/>, les mentions officielles
/// restent inchangées ; sans <paramref name="CouleurCarte"/>, la couleur de la carte scolaire aussi.</summary>
public sealed record ModifierIdentiteEtablissementApiRequest(
    string Nom, string? Ville, string? Region, string? Telephone, string? Email,
    string? LogoUrl, string? NomSignataire, string? FonctionSignataire, string? NumeroAgrement,
    MentionsOfficiellesApi? Mentions = null, string? CouleurCarte = null, bool? LogoCarteEnTete = null);

/// <summary>En-tête officiel des documents de l'école : intitulé de l'État, devise, ministères et direction régionale.</summary>
public sealed record MentionsOfficiellesApi(
    string IntituleEtat, string? DeviseNationale, string? MinistereGeneral, string? MinistereProfessionnel, string? DirectionRegionale);

/// <summary>Corps de la requête PUT /api/etablissement/parametres-academiques.</summary>
public sealed record ModifierParametresAcademiquesEtablissementApiRequest(
    decimal SeuilMoyennePassage, int DelaiJustificationAbsenceJours, int CapaciteMaxClasse,
    bool BlocageBulletinSiImpaye, bool GenerationMatriculeAutomatique, decimal? NoteConduiteParDefaut = null,
    decimal? CoefficientConduite = null);

/// <summary>Abstraction des opérations sur l'identité de l'établissement, portée aujourd'hui par
/// <see cref="ServiceEtablissement"/> (appel HTTP réel).</summary>
public interface IEtablissementRepository
{
    Task<EtablissementApiDto> ObtenirEtablissementAsync(CancellationToken ct);
    Task ModifierIdentiteAsync(ModifierIdentiteEtablissementApiRequest requete, CancellationToken ct);
    Task ModifierParametresAcademiquesAsync(ModifierParametresAcademiquesEtablissementApiRequest requete, CancellationToken ct);
}

/// <summary>Appelle les endpoints de gestion de l'identité de l'établissement de l'Api GénieSchool.</summary>
public sealed class ServiceEtablissement : ServiceApiBase, IEtablissementRepository
{
    /// <summary>Récupère l'identité de l'établissement du poste courant.</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<EtablissementApiDto> ObtenirEtablissementAsync(CancellationToken ct)
    {
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Get, "api/etablissement");
        using var reponse = await Http.SendAsync(requete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return (await reponse.Content.ReadFromJsonAsync<EtablissementApiDto>(cancellationToken: ct))!;
    }

    /// <summary>Modifie l'identité de l'établissement du poste courant (le secteur n'est jamais modifié).</summary>
    /// <param name="requete">Les nouvelles données d'identité.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task ModifierIdentiteAsync(ModifierIdentiteEtablissementApiRequest requete, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Put, "api/etablissement/identite");
        httpRequete.Content = JsonContent.Create(requete);
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));
    }

    public async Task ModifierParametresAcademiquesAsync(ModifierParametresAcademiquesEtablissementApiRequest requete, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Put, "api/etablissement/parametres-academiques");
        httpRequete.Content = JsonContent.Create(requete);
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));
    }
}
