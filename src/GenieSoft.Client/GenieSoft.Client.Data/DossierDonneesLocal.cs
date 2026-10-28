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
            return _memorise ??= Choisir(
                AppContext.BaseDirectory,
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GenieSoft"));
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
