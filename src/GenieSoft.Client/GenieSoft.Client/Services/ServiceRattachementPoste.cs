using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Domain.Regles;

namespace GenieSoft.Client.Services;

/// <summary>L'école d'un code de rattachement, telle que le poste la montre avant de s'y rattacher (« est-ce bien votre école ? »).</summary>
public sealed record EcoleRattachement(Guid EtablissementId, string Nom, string? Ville);

/// <summary>Levée quand le code ne mène à aucune école, ou que le serveur ne peut pas répondre : le message est prêt à afficher.</summary>
public sealed class RattachementEchoueException(string message) : Exception(message);

public interface IServiceRattachementPoste
{
    /// <exception cref="RattachementEchoueException">Code inconnu, trop d'essais, ou serveur injoignable.</exception>
    Task<EcoleRattachement> TrouverEcoleAsync(string code, CancellationToken ct);
}

/// <summary>Rattachement d'un poste neuf à son école (2026-10-28) : GET api/rattachement/{code}, sans compte ni jeton — le poste n'a encore
/// ni l'un ni l'autre. Attend un serveur endormi comme la connexion (<see cref="ServiceApiBase.DelaisReveilServeurParDefaut"/>).</summary>
public sealed class ServiceRattachementPoste : ServiceApiBase, IServiceRattachementPoste
{
    public const string MessageCodeInconnu =
        "Aucune école ne correspond à ce code. Vérifiez-le sur la fiche de l'école ou auprès du support GénieSoft.";

    public const string MessageTropDEssais = "Trop d'essais en peu de temps. Patientez quelques minutes puis réessayez.";

    public const string MessageServeurInjoignable =
        "Impossible de joindre le serveur GénieSchool. Vérifiez la connexion Internet du poste puis réessayez.";

    private readonly IReadOnlyList<TimeSpan> _delaisReveilServeur;

    public ServiceRattachementPoste() : this(DelaisReveilServeurParDefaut)
    {
    }

    public ServiceRattachementPoste(IReadOnlyList<TimeSpan> delaisReveilServeur) => _delaisReveilServeur = delaisReveilServeur;

    public async Task<EcoleRattachement> TrouverEcoleAsync(string code, CancellationToken ct)
    {
        var chemin = $"api/rattachement/{Uri.EscapeDataString(ReglesCodeRattachement.Normaliser(code))}";
        HttpResponseMessage reponse;
        try
        {
            reponse = await EnvoyerEnAttendantLeReveilAsync(() => Http.GetAsync(chemin, ct), _delaisReveilServeur, ct);
        }
        catch (HttpRequestException)
        {
            throw new RattachementEchoueException(MessageServeurInjoignable);
        }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested)
        {
            throw new RattachementEchoueException(ServiceAuthentification.MessageServeurTropLent);
        }

        using (reponse)
        {
            if (reponse.StatusCode == HttpStatusCode.NotFound)
                throw new RattachementEchoueException(MessageCodeInconnu);
            if (reponse.StatusCode == HttpStatusCode.TooManyRequests)
                throw new RattachementEchoueException(MessageTropDEssais);
            if (!reponse.IsSuccessStatusCode)
                throw new RattachementEchoueException(ServiceAuthentification.MessageServeurIndisponible);

            try
            {
                return await reponse.Content.ReadFromJsonAsync<EcoleRattachement>(cancellationToken: ct)
                    ?? throw new RattachementEchoueException(ServiceAuthentification.MessageServeurIndisponible);
            }
            catch (Exception e) when (e is JsonException or NotSupportedException)
            {
                // « Succès » qui n'est pas du JSON (portail captif, proxy) : ce n'est pas notre serveur.
                throw new RattachementEchoueException(ServiceAuthentification.MessageServeurIndisponible);
            }
        }
    }
}
