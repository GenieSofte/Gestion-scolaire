using System;
using System.IO;
using System.Text.Json;

namespace GenieSoft.Client.Configuration;

/// <summary>
/// Configuration propre à ce poste (établissement rattaché, URL de l'Api),
/// lue depuis "client.settings.json" à côté de l'exécutable. Un poste est
/// installé pour un seul établissement — cette valeur ne se ressaisit jamais
/// à la connexion, elle est fixée une fois lors de l'installation du poste.
/// </summary>
public sealed class ConfigurationClient
{
    private const string NomFichier = "client.settings.json";

    /// <summary>Url de base de l'Api GénieSchool (ex. "http://localhost:5139").</summary>
    public required string ApiBaseUrl { get; init; }

    /// <summary>Identifiant de l'établissement rattaché à ce poste.</summary>
    public required Guid EtablissementId { get; init; }

    private static ConfigurationClient? _actuelle;

    /// <summary>Instance chargée au premier accès et réutilisée ensuite.</summary>
    public static ConfigurationClient Actuelle => _actuelle ??= Charger();

    /// <summary>Réservé aux tests : remplace la configuration chargée sans
    /// passer par "client.settings.json". Utilisé pour choisir l'établissement
    /// lu par les services (ex. ServiceAuthLocale) sans écrire sur le disque.
    /// Ne déclenche pas <see cref="Charger"/> : le champ de secours est
    /// affecté directement, avant tout accès à <see cref="Actuelle"/>.</summary>
    public static void DefinirPourLesTests(ConfigurationClient configuration) => _actuelle = configuration;

    /// <summary>Réécrit "client.settings.json" avec un nouvel établissement
    /// (provisionnement d'un poste neuf, voir AmorcageViewModel) — ne touche
    /// JAMAIS <see cref="_actuelle"/> : la valeur en mémoire reste fixée
    /// jusqu'au redémarrage du processus, conformément à l'invariant
    /// documenté en tête de cette classe ("fixée une fois").</summary>
    public static void EcrireEtablissementId(Guid etablissementId)
    {
        var chemin = Path.Combine(AppContext.BaseDirectory, NomFichier);
        var apiBaseUrl = File.Exists(chemin)
            ? JsonSerializer.Deserialize<ConfigurationClient>(File.ReadAllText(chemin), new JsonSerializerOptions { PropertyNameCaseInsensitive = true })?.ApiBaseUrl
            : null;

        var nouvelleConfiguration = new ConfigurationClient
        {
            ApiBaseUrl = apiBaseUrl ?? Actuelle.ApiBaseUrl,
            EtablissementId = etablissementId,
        };

        File.WriteAllText(chemin, JsonSerializer.Serialize(nouvelleConfiguration, new JsonSerializerOptions { WriteIndented = true }));
    }

    private static ConfigurationClient Charger()
    {
        var chemin = Path.Combine(AppContext.BaseDirectory, NomFichier);
        if (!File.Exists(chemin))
        {
            throw new FileNotFoundException(
                $"Fichier de configuration du poste introuvable : '{chemin}'. " +
                "Ce poste doit être configuré avec un établissement avant utilisation.",
                chemin);
        }

        var json = File.ReadAllText(chemin);
        var config = JsonSerializer.Deserialize<ConfigurationClient>(json, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
        });

        return config ?? throw new InvalidDataException($"Fichier de configuration invalide : '{chemin}'.");
    }
}
