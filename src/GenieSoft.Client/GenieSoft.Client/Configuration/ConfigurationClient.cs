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

    /// <summary>Url de base de l'Api GénieSoft (ex. "http://localhost:5139").</summary>
    public required string ApiBaseUrl { get; init; }

    /// <summary>Identifiant de l'établissement rattaché à ce poste.</summary>
    public required Guid EtablissementId { get; init; }

    /// <summary>Instance chargée au premier accès et réutilisée ensuite.</summary>
    public static ConfigurationClient Actuelle { get; } = Charger();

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
