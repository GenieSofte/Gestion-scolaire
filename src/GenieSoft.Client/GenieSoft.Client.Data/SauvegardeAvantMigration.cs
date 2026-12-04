namespace GenieSoft.Client.Data;

/// <summary>Travaux 13a / 14a : avant de faire passer la base locale au format d'une nouvelle version, on la copie
/// (sauvegardes/avant-migration-*.db, 3 dernières gardées). Si la mise à jour échoue, la copie est remise : les données
/// du poste, y compris les saisies pas encore envoyées, restent intactes.</summary>
public static class SauvegardeAvantMigration
{
    public const int NombreGarde = 3;
    public const string MessageEchec =
        "La mise à jour n'a pas pu s'appliquer. Vos données sont intactes. Contactez l'administrateur.";

    private static readonly string[] Suffixes = ["", "-wal", "-shm"];

    /// <summary>Copie le fichier (et ses fichiers WAL) ; renvoie le chemin de la copie, ou null si la base n'existe pas encore.</summary>
    public static string? Copier(string cheminBase, string etiquette, DateTime maintenant)
    {
        if (!File.Exists(cheminBase)) return null;
        var dossier = Path.Combine(Path.GetDirectoryName(cheminBase)!, "sauvegardes");
        Directory.CreateDirectory(dossier);
        var nettoyee = string.Concat(etiquette.Select(c => char.IsLetterOrDigit(c) || c is '-' or '_' or '.' ? c : '_'));
        var copie = Path.Combine(dossier, $"avant-migration-{maintenant:yyyyMMdd-HHmmss}-{nettoyee}.db");
        foreach (var s in Suffixes)
            if (File.Exists(cheminBase + s)) File.Copy(cheminBase + s, copie + s, overwrite: true);

        // Rotation : les plus anciennes au-delà de NombreGarde partent (avec leurs fichiers WAL).
        foreach (var ancienne in Directory.GetFiles(dossier, "avant-migration-*.db").OrderByDescending(f => f, StringComparer.Ordinal).Skip(NombreGarde))
            foreach (var s in Suffixes)
                File.Delete(ancienne + s);
        return copie;
    }

    /// <summary>Remet la copie à la place de la base (les fichiers WAL absents de la copie sont retirés).</summary>
    public static void Restaurer(string copie, string cheminBase)
    {
        foreach (var s in Suffixes)
        {
            if (File.Exists(copie + s)) File.Copy(copie + s, cheminBase + s, overwrite: true);
            else if (File.Exists(cheminBase + s)) File.Delete(cheminBase + s);
        }
    }
}

/// <summary>La base locale n'a pas pu passer au nouveau format ; elle a été remise telle qu'avant.</summary>
public sealed class MigrationLocaleEchoueeException(Exception cause)
    : Exception(SauvegardeAvantMigration.MessageEchec, cause);
