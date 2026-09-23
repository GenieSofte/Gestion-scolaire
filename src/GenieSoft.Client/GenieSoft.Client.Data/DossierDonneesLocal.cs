namespace GenieSoft.Client.Data;

/// <summary>
/// Détermine le dossier où vivent la base locale et l'identifiant
/// d'appareil : le dossier de l'application s'il est inscriptible (ou si la
/// base y existe déjà — on ne déplace jamais un fichier existant), sinon
/// le dossier de données utilisateur.
/// </summary>
public static class DossierDonneesLocal
{
    private static readonly object Verrou = new();
    private static string? _memorise;

    public static string Resoudre()
    {
        lock (Verrou)
        {
            return _memorise ??= Calculer();
        }
    }

    private static string Calculer()
    {
        var applicatif = AppContext.BaseDirectory;
        if (File.Exists(Path.Combine(applicatif, "geniesoft-local.db")) || EstInscriptible(applicatif))
        {
            return applicatif;
        }

        var repli = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GenieSoft");
        Directory.CreateDirectory(repli);
        return repli;
    }

    private static bool EstInscriptible(string dossier)
    {
        try
        {
            var test = Path.Combine(dossier, $".ecriture-{Guid.NewGuid():N}.tmp");
            File.WriteAllText(test, "x");
            File.Delete(test);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
