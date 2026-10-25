using System.IO;
using System.Reflection;

namespace GenieSoft.Client.Services;

/// <summary>Textes des documents légaux inclus dans le poste (dossier Juridique, ressources du programme). Changer le texte des
/// conditions d'utilisation impose de changer <see cref="VersionConditionsUtilisation"/> : chaque utilisateur devra alors les
/// accepter à nouveau à sa connexion suivante (article 14 des conditions).</summary>
public static class DocumentsLegauxClient
{
    /// <summary>Version en vigueur des conditions d'utilisation (20 caractères au plus, voir DocumentsLegaux.LongueurMaxVersion).</summary>
    public const string VersionConditionsUtilisation = "2026-10-25";

    /// <summary>Date de cette version, telle qu'affichée à l'utilisateur.</summary>
    public const string DateConditionsUtilisation = "25 octobre 2026";

    public static string ConditionsUtilisation => Lire("conditions-utilisation.md");

    public static string PolitiqueConfidentialite => Lire("politique-confidentialite.md");

    private static string Lire(string nomFichier)
    {
        using var flux = Assembly.GetExecutingAssembly().GetManifestResourceStream($"GenieSoft.Client.Juridique.{nomFichier}")
            ?? throw new FileNotFoundException($"Document légal introuvable dans le programme : {nomFichier}.");
        using var lecteur = new StreamReader(flux);
        return lecteur.ReadToEnd();
    }
}
