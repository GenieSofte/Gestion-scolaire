using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using GenieSoft.Client.Data;

namespace GenieSoft.Client.Configuration;

/// <summary>
/// Configuration propre à ce poste. Deux fichiers depuis la préparation de l'installateur (2026-10-28) :
/// <list type="bullet">
/// <item>"client.settings.json" à côté de l'exécutable : l'URL de l'Api, livrée avec le programme (le dossier du programme n'est pas
/// inscriptible une fois installé) ;</item>
/// <item>"poste.json" dans le dossier de données (<see cref="DossierDonneesLocal"/>, celui de la base) : l'école du poste, écrite au premier
/// lancement par le rattachement (code affiché au tableau de bord GénieSoft).</item>
/// </list>
/// Un poste configuré à la main avant l'installateur garde l'"EtablissementId" de son "client.settings.json". Une fois fixée, l'école ne change
/// plus pendant la vie du processus.
/// </summary>
public sealed class ConfigurationClient
{
    private const string NomFichier = "client.settings.json";
    private const string NomFichierPoste = "poste.json";

    private static readonly JsonSerializerOptions OptionsLecture = new() { PropertyNameCaseInsensitive = true };

    /// <summary>Url de base de l'Api GénieSchool (ex. "http://localhost:5139").</summary>
    public required string ApiBaseUrl { get; init; }

    /// <summary>Identifiant de l'établissement rattaché à ce poste ; <see cref="Guid.Empty"/> tant que le poste n'est pas rattaché.</summary>
    public Guid EtablissementId { get; init; }

    /// <summary>Faux sur un poste tout juste installé : l'écran de rattachement s'ouvre au lieu de la connexion.</summary>
    [JsonIgnore]
    public bool EstRattache => EtablissementId != Guid.Empty;

    private static ConfigurationClient? _actuelle;

    /// <summary>Instance chargée au premier accès et réutilisée ensuite.</summary>
    public static ConfigurationClient Actuelle => _actuelle ??= Charger(AppContext.BaseDirectory, DossierDonneesLocal.Resoudre());

    /// <summary>Réservé aux tests : remplace la configuration chargée sans
    /// passer par "client.settings.json". Utilisé pour choisir l'établissement
    /// lu par les services (ex. ServiceAuthLocale) sans écrire sur le disque.
    /// Ne déclenche pas <see cref="Charger(string, string)"/> : le champ de secours est
    /// affecté directement, avant tout accès à <see cref="Actuelle"/>.</summary>
    public static void DefinirPourLesTests(ConfigurationClient configuration) => _actuelle = configuration;

    /// <summary>Rattache ce poste à son école : l'écrit dans le dossier de données et, si le poste n'en avait aucune, l'adopte tout de suite —
    /// aucun écran n'a encore pu lire d'établissement, la connexion peut suivre sans redémarrer. Un poste déjà rattaché garde en mémoire son
    /// école jusqu'au redémarrage (provisionnement, voir AmorcageViewModel).</summary>
    public static void Rattacher(Guid etablissementId)
    {
        EnregistrerRattachement(DossierDonneesLocal.Resoudre(), etablissementId);
        if (!Actuelle.EstRattache)
            _actuelle = new ConfigurationClient { ApiBaseUrl = Actuelle.ApiBaseUrl, EtablissementId = etablissementId };
    }

    /// <summary>Écrit "poste.json" dans <paramref name="dossierDonnees"/>.</summary>
    public static void EnregistrerRattachement(string dossierDonnees, Guid etablissementId)
    {
        if (etablissementId == Guid.Empty)
            throw new ArgumentException("L'établissement du poste est obligatoire.", nameof(etablissementId));

        File.WriteAllText(
            Path.Combine(dossierDonnees, NomFichierPoste),
            JsonSerializer.Serialize(new RattachementPoste(etablissementId), new JsonSerializerOptions { WriteIndented = true }));
    }

    /// <summary>Lit l'URL de l'Api à côté du programme, puis l'école du poste dans le dossier de données (à défaut, l'ancien réglage).</summary>
    public static ConfigurationClient Charger(string dossierProgramme, string dossierDonnees)
    {
        var chemin = Path.Combine(dossierProgramme, NomFichier);
        if (!File.Exists(chemin))
        {
            throw new FileNotFoundException(
                $"Fichier de configuration du poste introuvable : '{chemin}'. " +
                "Le programme doit être livré avec l'adresse du serveur GénieSchool.",
                chemin);
        }

        var livree = JsonSerializer.Deserialize<ConfigurationClient>(File.ReadAllText(chemin), OptionsLecture)
            ?? throw new InvalidDataException($"Fichier de configuration invalide : '{chemin}'.");
        if (!EstAdresseChiffree(livree.ApiBaseUrl))
        {
            throw new InvalidDataException(
                $"Adresse du serveur refusée dans '{chemin}' : « {livree.ApiBaseUrl} ». Elle doit commencer par https:// " +
                "(sinon mots de passe et données des élèves passeraient en clair sur le réseau).");
        }

        var rattachement = LireRattachement(Path.Combine(dossierDonnees, NomFichierPoste));
        return rattachement is { EtablissementId: var ecole } && ecole != Guid.Empty
            ? new ConfigurationClient { ApiBaseUrl = livree.ApiBaseUrl, EtablissementId = ecole }
            : livree;
    }

    /// <summary>https, ou http vers ce PC lui-même (Api de développement lancée en local, rien ne sort sur le réseau).</summary>
    private static bool EstAdresseChiffree(string? adresse) =>
        Uri.TryCreate(adresse, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttps || (uri.Scheme == Uri.UriSchemeHttp && uri.IsLoopback));

    private static RattachementPoste? LireRattachement(string chemin)
    {
        if (!File.Exists(chemin)) return null;
        try
        {
            return JsonSerializer.Deserialize<RattachementPoste>(File.ReadAllText(chemin), OptionsLecture);
        }
        catch (JsonException)
        {
            // Fichier abîmé : le poste repasse par le rattachement plutôt que de s'arrêter au démarrage.
            return null;
        }
    }

    private sealed record RattachementPoste(Guid EtablissementId);
}
