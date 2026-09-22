using System;
using System.IO;
using System.Text.Json;

namespace GenieSoft.Client.Configuration;

/// <summary>
/// Préférences propres à ce poste, lues/écrites depuis "preferences.json" à
/// côté de l'exécutable — distinct de <see cref="ConfigurationClient"/>
/// ("client.settings.json"), dont le modèle est "fixé une fois à
/// l'installation, jamais rechargé" : ces préférences-ci sont au contraire
/// destinées à changer librement pendant la vie du poste (ex. le thème,
/// 2026-09-21). Contrairement à ConfigurationClient, l'absence du fichier
/// n'est jamais une erreur : <see cref="Charger"/> retombe silencieusement
/// sur les valeurs par défaut (premier lancement du poste).
/// </summary>
public sealed record PreferencesLocales(string Theme = "system")
{
    private const string NomFichier = "preferences.json";

    public static PreferencesLocales Charger()
    {
        var chemin = Path.Combine(AppContext.BaseDirectory, NomFichier);
        if (!File.Exists(chemin))
            return new PreferencesLocales();

        try
        {
            var json = File.ReadAllText(chemin);
            return JsonSerializer.Deserialize<PreferencesLocales>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
                ?? new PreferencesLocales();
        }
        catch (Exception ex) when (ex is IOException or JsonException)
        {
            return new PreferencesLocales();
        }
    }

    public void Enregistrer()
    {
        var chemin = Path.Combine(AppContext.BaseDirectory, NomFichier);
        File.WriteAllText(chemin, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
    }
}
