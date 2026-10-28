using System.IO;
using System.Reflection;

namespace GenieSoft.Client.Services;

/// <summary>Texte du guide d'utilisation (dossier Aide, ressource du programme : lisible hors ligne). Le même fichier produit le PDF livré
/// par l'installateur (installeur/generer-guide-pdf.sh) : quand le comportement d'un écran change, mettre à jour son chapitre.</summary>
public static class GuideUtilisationClient
{
    public static string Texte
    {
        get
        {
            using var flux = Assembly.GetExecutingAssembly().GetManifestResourceStream("GenieSoft.Client.Aide.guide-utilisation.md")
                ?? throw new FileNotFoundException("Guide d'utilisation introuvable dans le programme.");
            using var lecteur = new StreamReader(flux);
            return lecteur.ReadToEnd();
        }
    }
}
