using System.Text.RegularExpressions;

namespace GenieSoft.MiseAJour.Service;

/// <summary>Règles pures (testables hors Windows) de ce que le service accepte d'installer.</summary>
public static partial class RegleDemande
{
    /// <summary>Seul un installateur téléchargé par le logiciel, dans le dossier de données d'un compte, est accepté.</summary>
    [GeneratedRegex(@"^[A-Za-z]:\\Users\\[^\\]+\\AppData\\Local\\GenieSoft\\mises-a-jour\\GenieSchool-Installation-(\d+\.\d+\.\d+)\.exe$", RegexOptions.IgnoreCase)]
    private static partial Regex CheminAutorise();

    /// <summary>Lit « RELANCER|chemin » ou « SIMPLE|chemin ». Renvoie la version visée, ou null si la demande est refusée.</summary>
    public static (string Chemin, string Version)? Lire(string? ligne)
    {
        if (string.IsNullOrWhiteSpace(ligne)) return null;
        var parties = ligne.Split('|', 2);
        if (parties.Length != 2 || parties[0] is not ("RELANCER" or "SIMPLE")) return null;
        var chemin = parties[1].Trim();
        if (chemin.Contains("..", StringComparison.Ordinal)) return null;
        var m = CheminAutorise().Match(chemin);
        return m.Success ? (chemin, m.Groups[1].Value) : null;
    }

    /// <summary>§245 : sous ProgramData, tout utilisateur pouvait créer d'avance la copie et la remplacer entre la vérification
    /// et le lancement (exécution en SYSTEM). Le profil du compte du service (systemprofile pour SYSTEM) est fermé aux utilisateurs.</summary>
    public static string DossierPrive { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GenieSoft", "MiseAJour");

    public static bool EstPlusRecente(string annoncee, string? installee) =>
        Version.TryParse(annoncee, out var a) && (!Version.TryParse(installee, out var i) || a > i);
}
