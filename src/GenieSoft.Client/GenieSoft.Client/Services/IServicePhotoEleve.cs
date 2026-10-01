using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Validation échouée d'une photo d'élève (taille, format) — message
/// déjà prêt à afficher à l'utilisateur, même convention qu'AppelApiEchoueException.</summary>
public sealed class PhotoInvalideException(string message) : System.Exception(message);

/// <summary>
/// Stocke la photo d'un élève sur le disque local (jamais en base — les
/// colonnes SQLite/Postgres ne portent qu'un nom de fichier, voir
/// Eleve.PhotoNomFichier) et la retrouve. Hors-ligne par nature : le fichier
/// ne quitte jamais cet appareil tant que la synchronisation de fichiers
/// n'existe pas (RAPPORT.md §39) — seul le NOM du fichier, un simple champ
/// scalaire, est synchronisé comme n'importe quel autre champ d'Eleve.
/// </summary>
public interface IServicePhotoEleve
{
    /// <summary>Valide (taille ≤ 5 Mo, format JPG/PNG détecté par signature
    /// binaire — jamais par l'extension du fichier d'origine, qui peut
    /// mentir) puis enregistre la photo dans le dossier local "photos".</summary>
    /// <param name="contenu">Le flux complet de la photo choisie.</param>
    /// <param name="nomFichierOriginal">Nom du fichier choisi par l'utilisateur, pour les messages d'erreur uniquement.</param>
    /// <returns>Le nom de fichier à stocker sur Eleve.PhotoNomFichier.</returns>
    /// <exception cref="PhotoInvalideException">Taille ou format refusé, message prêt à afficher.</exception>
    Task<string> EnregistrerAsync(Stream contenu, string nomFichierOriginal, CancellationToken ct);

    /// <summary>Chemin complet d'une photo déjà enregistrée SUR CET APPAREIL,
    /// ou null si absente (jamais déposée ici, ou pas encore synchronisée
    /// depuis un autre appareil).</summary>
    string? ResoudreChemin(string? nomFichier);
}
