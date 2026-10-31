using System;
using System.IO;
using System.Threading.Tasks;

namespace GenieSoft.Client.Views.Documents;

/// <summary>
/// Dépose le PDF d'un bulletin à imprimer dans un dossier temporaire, d'où le lecteur PDF du système l'ouvre (RAPPORT.md §122). Aucune
/// bibliothèque d'impression n'existe dans l'application : « Imprimer » produit le même PDF que « Exporter », et c'est le lecteur
/// qui parle à l'imprimante. Chaque impression a son sous-dossier, pour que le lecteur affiche le vrai nom du fichier sans qu'une
/// impression n'écrase l'autre. Public : aucun InternalsVisibleTo n'existe vers les tests.
/// </summary>
public static class FichiersImpressionBulletins
{
    /// <summary>Âge à partir duquel un ancien PDF d'impression est supprimé, au prochain dépôt.</summary>
    public static readonly TimeSpan DureeDeVie = TimeSpan.FromDays(1);

    /// <summary>Dossier des impressions, sous le profil local de l'utilisateur (AUDIT W4 : plus dans le dossier temporaire commun).</summary>
    public static string DossierParDefaut => Path.Combine(DossierRacine, "impressions");

    /// <summary>Racine des fichiers d'impression : %LOCALAPPDATA%\GenieSoft, repli sur le dossier temporaire si le profil n'en a pas.</summary>
    public static string DossierRacine
    {
        get
        {
            var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            return Path.Combine(string.IsNullOrEmpty(local) ? Path.GetTempPath() : local, "GenieSoft");
        }
    }

    /// <summary>AUDIT W4 : au démarrage et à l'arrêt, tout PDF d'impression laissé par une session précédente part, sans attendre la
    /// prochaine impression. Un fichier encore ouvert dans un lecteur reste et partira la fois suivante.</summary>
    public static void PurgerTout(params string[] dossiers)
    {
        foreach (var dossier in dossiers)
        {
            try
            {
                Purger(dossier, DateTimeOffset.MaxValue, TimeSpan.Zero);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Le démarrage et l'arrêt ne doivent jamais échouer pour un fichier d'impression.
            }
        }
    }

    /// <summary>Écrit le contenu dans un nouveau sous-dossier et rend le chemin du fichier. Supprime d'abord les impressions de plus
    /// d'un jour. <paramref name="nomFichier"/> est réduit à un nom simple (jamais de chemin) ; vide, il devient « bulletins.pdf ».
    /// <paramref name="dureeDeVie"/> : plus courte pour un contenu sensible (codes de secours), <see cref="DureeDeVie"/> par défaut.</summary>
    public static async Task<string> EcrireAsync(
        Stream contenu, string nomFichier, string? dossier = null, DateTimeOffset? maintenant = null, TimeSpan? dureeDeVie = null)
    {
        dossier ??= DossierParDefaut;
        Directory.CreateDirectory(dossier);
        Purger(dossier, maintenant ?? DateTimeOffset.UtcNow, dureeDeVie);

        var sousDossier = Path.Combine(dossier, Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(sousDossier);
        var chemin = Path.Combine(sousDossier, NomSimple(nomFichier));

        await using var fichier = new FileStream(chemin, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
        await contenu.CopyToAsync(fichier);
        return chemin;
    }

    /// <summary>Supprime les sous-dossiers d'impression plus vieux que <see cref="DureeDeVie"/>. Un dossier que le système ne laisse pas
    /// supprimer (PDF encore ouvert dans un lecteur) reste : il partira à une prochaine impression.</summary>
    public static void Purger(string dossier, DateTimeOffset maintenant, TimeSpan? dureeDeVie = null)
    {
        var limite = dureeDeVie ?? DureeDeVie;
        if (!Directory.Exists(dossier)) return;

        foreach (var ancien in Directory.EnumerateDirectories(dossier))
        {
            try
            {
                if (maintenant.UtcDateTime - Directory.GetLastWriteTimeUtc(ancien) > limite) Directory.Delete(ancien, recursive: true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Rien à faire : l'impression en cours ne doit pas échouer pour un vieux fichier.
            }
        }
    }

    private static string NomSimple(string nomFichier)
    {
        var nom = Path.GetFileName(nomFichier.Replace('\\', '/')).Trim();
        foreach (var interdit in Path.GetInvalidFileNameChars()) nom = nom.Replace(interdit, '-');
        return nom.Trim('.').Length > 0 ? nom : "bulletins.pdf";
    }
}
