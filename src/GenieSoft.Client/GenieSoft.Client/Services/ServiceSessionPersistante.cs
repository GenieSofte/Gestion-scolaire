using System;
using System.IO;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using Microsoft.AspNetCore.DataProtection;

namespace GenieSoft.Client.Services;

/// <summary>
/// Persiste la session de connexion d'un poste ("Rester connecté sur ce poste",
/// ConnexionView) d'un lancement de l'application à l'autre. Même stratégie de
/// protection au repos que ChiffrementBaseLocale (Client.Data, RAPPORT.md §28) —
/// Data Protection, trousseau de clés dans un dossier séparé du secret qu'il
/// protège — mais volontairement DÉCOUPLÉE de cette classe : chiffrer un fichier
/// SQLite et persister une identité de session sont deux préoccupations sans
/// rapport, chacune avec son propre trousseau plutôt que de les coupler pour
/// économiser un dossier.
///
/// Ne persiste JAMAIS le mot de passe ni un jeton JWT (durée de vie courte,
/// pensé pour des appels serveur, pas pour restaurer une identité) : uniquement
/// l'identifiant utilisateur, à revalider en base locale à chaque restauration
/// (compte toujours actif, toujours non verrouillé — voir
/// IServiceRestaurationSessionLocale.RestaurerAsync) plutôt que de faire
/// confiance aveuglément au contenu persisté. Un fichier copié sur un autre
/// poste est illisible : Data Protection lie la clé de déchiffrement au
/// trousseau local, exactement comme la clé de chiffrement de la base locale.
/// </summary>
public sealed class ServiceSessionPersistante : IServiceSessionPersistante
{
    private const string NomDossierCles = "cles-session";
    private const string NomFichier = "session-persistante.dat";
    private const string ObjectifProtection = "GenieSoft.Client.Services.ServiceSessionPersistante.v1";
    /// <summary>AUDIT Z9 : une journée de travail (12 h) au lieu de 30 jours.</summary>
    private static readonly TimeSpan DureeValidite = TimeSpan.FromHours(12);

    private readonly string _dossierDonnees;

    public ServiceSessionPersistante() : this(DossierDonneesLocal.Resoudre())
    {
    }

    /// <summary>Réservé aux tests : un dossier de données isolé plutôt que celui,
    /// mémorisé une fois pour tout le processus, de <see cref="DossierDonneesLocal"/>.</summary>
    public ServiceSessionPersistante(string dossierDonnees) => _dossierDonnees = dossierDonnees;

    private sealed record SessionPersisteeDto(Guid UtilisateurId, Guid EtablissementId, DateTime ExpirationUtc);

    public async Task EnregistrerAsync(Guid utilisateurId, CancellationToken ct)
    {
        var contenu = new SessionPersisteeDto(utilisateurId, ConfigurationClient.Actuelle.EtablissementId, DateTime.UtcNow.Add(DureeValidite));
        var protege = ObtenirProtecteur().Protect(JsonSerializer.Serialize(contenu));
        await File.WriteAllTextAsync(CheminFichier(), protege, ct);
    }

    public async Task<Guid?> LireAsync(CancellationToken ct)
    {
        var chemin = CheminFichier();
        if (!File.Exists(chemin)) return null;

        SessionPersisteeDto? contenu;
        try
        {
            var protege = await File.ReadAllTextAsync(chemin, ct);
            contenu = JsonSerializer.Deserialize<SessionPersisteeDto>(ObtenirProtecteur().Unprotect(protege));
        }
        catch (Exception e) when (e is CryptographicException or JsonException or IOException)
        {
            // Fichier corrompu, trousseau perdu/changé (ex. profil OS différent) : pas une
            // erreur à remonter à l'utilisateur, juste une session qu'on ne peut plus
            // restaurer — repli silencieux sur l'écran de connexion normal.
            Effacer();
            return null;
        }

        if (contenu is null || contenu.EtablissementId != ConfigurationClient.Actuelle.EtablissementId || contenu.ExpirationUtc <= DateTime.UtcNow)
        {
            Effacer();
            return null;
        }

        return contenu.UtilisateurId;
    }

    public void Effacer()
    {
        var chemin = CheminFichier();
        if (File.Exists(chemin)) File.Delete(chemin);
    }

    private string CheminFichier() => Path.Combine(_dossierDonnees, NomFichier);

    /// <summary>Sous Windows, trousseau scellé au compte Windows (<see cref="TrousseauClesPoste"/>, 2026-10-28). Une session enregistrée avec
    /// l'ancien trousseau en clair ne se relit plus : elle est effacée (<see cref="LireAsync"/>), l'utilisateur se reconnecte une fois.</summary>
    private IDataProtector ObtenirProtecteur()
    {
        var trousseau = TrousseauClesPoste.Actuel;
        trousseau.SupprimerAncien(_dossierDonnees, NomDossierCles);
        return trousseau.Protecteur(Path.Combine(_dossierDonnees, trousseau.Nommer(NomDossierCles)), ObjectifProtection);
    }
}
