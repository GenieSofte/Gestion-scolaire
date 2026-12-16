namespace GenieSoft.Client.Data;

/// <summary>
/// Détermine le dossier où vivent la base locale, l'identifiant d'appareil, le rattachement et les préférences du poste : le dossier de
/// données de l'utilisateur (%LOCALAPPDATA%\GenieSoft sous Windows), sauf pour un poste dont la base est déjà à côté du programme — on ne
/// déplace jamais un fichier existant.
///
/// Avant le tour de sécurité d'avant l'installateur (2026-10-28), un dossier du programme inscriptible suffisait à y ranger les données.
/// Or un installateur lance le programme en administrateur à la fin de l'installation : la base aurait été créée dans Program Files,
/// lisible par tous les comptes du PC, puis plus inscriptible au lancement normal.
/// </summary>
public static class DossierDonneesLocal
{
    private const string NomFichierBase = "geniesoft-local.db";

    private static readonly object Verrou = new();
    private static string? _memorise;

    public static string Resoudre()
    {
        lock (Verrou)
        {
            if (_memorise is not null) return _memorise;
            _memorise = Choisir(
                AppContext.BaseDirectory,
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GenieSoft"));
            RestreindreAuProprietaire(_memorise);
            return _memorise;
        }
    }

    /// <summary>Réservé aux projets de tests du poste, appelé au chargement de leur assemblée avant tout test : base, clés, rattachement et
    /// préférences vont dans un dossier temporaire neuf, effacé à la fin du processus, jamais dans celui de l'utilisateur (RAPPORT §226 :
    /// les tests remplissaient la base de développement). Échoue si le dossier est déjà résolu : quelque chose aurait déjà pu écrire chez
    /// l'utilisateur. Public : aucun InternalsVisibleTo n'existe vers les tests.</summary>
    public static string RedirigerPourTests()
    {
        string dossier;
        lock (Verrou)
        {
            if (_memorise is not null)
            {
                throw new InvalidOperationException(
                    $"Le dossier des données du poste est déjà résolu ({_memorise}) : la redirection des tests arrive trop tard.");
            }

            dossier = _memorise = Directory.CreateTempSubdirectory("geniesoft-tests-").FullName;
        }

        AppDomain.CurrentDomain.ProcessExit += (_, _) =>
        {
            try
            {
                Directory.Delete(dossier, recursive: true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Un fichier encore ouvert (Windows) laisse le dossier au ménage du dossier temporaire du système.
            }
        };
        return dossier;
    }

    /// <summary>Audit S4 : sous Linux et macOS, le dossier (base, clés, préférences) n'est ouvert qu'à son propriétaire (700) ;
    /// sans cela la base et son trousseau étaient lisibles par les autres comptes de la machine. Windows : les droits
    /// du profil utilisateur font déjà ce travail. Un échec (dossier d'un autre compte, système de fichiers sans droits Unix)
    /// n'empêche pas de démarrer.</summary>
    public static void RestreindreAuProprietaire(string dossier)
    {
        if (OperatingSystem.IsWindows()) return;
        try
        {
            File.SetUnixFileMode(dossier, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or PlatformNotSupportedException)
        {
        }
    }

    public static string Choisir(string dossierProgramme, string dossierUtilisateur)
    {
        if (File.Exists(Path.Combine(dossierProgramme, NomFichierBase)))
        {
            return dossierProgramme;
        }

        Directory.CreateDirectory(dossierUtilisateur);
        return dossierUtilisateur;
    }
}
