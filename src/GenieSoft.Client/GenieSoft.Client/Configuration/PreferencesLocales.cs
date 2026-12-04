using System;
using System.IO;
using System.Text.Json;
using GenieSoft.Client.Data;

namespace GenieSoft.Client.Configuration;

/// <summary>
/// Préférences propres à ce poste (ex. le thème, 2026-09-21), dans "preferences.json" — distinct de <see cref="ConfigurationClient"/>, dont
/// l'école est "fixée une fois" : celles-ci changent librement pendant la vie du poste. L'absence du fichier n'est jamais une erreur :
/// <see cref="Charger()"/> retombe silencieusement sur les valeurs par défaut (premier lancement du poste).
///
/// Depuis la préparation de l'installateur (2026-10-28), le fichier vit dans le dossier de données (celui de la base), le dossier du
/// programme n'étant plus inscriptible une fois installé ; un ancien fichier laissé à côté du programme est encore lu.
/// </summary>
/// <param name="DerniereVersionLancee">Travail 14b : version au dernier lancement, pour annoncer « à jour » une fois après une mise à jour.</param>
/// <param name="BarreLaterale">Travail 9b : couleur de la barre latérale (<see cref="GenieSoft.Client.Services.PaletteBarreLaterale"/>), par poste.</param>
public sealed record PreferencesLocales(string Theme = "system", string BarreLaterale = GenieSoft.Client.Services.PaletteBarreLaterale.ParDefaut,
    string? DerniereVersionLancee = null)
{
    private const string NomFichier = "preferences.json";

    public static PreferencesLocales Charger() => Charger(AppContext.BaseDirectory, DossierDonneesLocal.Resoudre());

    public static PreferencesLocales Charger(string dossierProgramme, string dossierDonnees)
    {
        var chemin = Path.Combine(dossierDonnees, NomFichier);
        if (!File.Exists(chemin))
            chemin = Path.Combine(dossierProgramme, NomFichier);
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

    public void Enregistrer() => Enregistrer(DossierDonneesLocal.Resoudre());

    public void Enregistrer(string dossierDonnees)
    {
        var chemin = Path.Combine(dossierDonnees, NomFichier);
        File.WriteAllText(chemin, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
    }
}
