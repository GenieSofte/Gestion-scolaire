using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Validation échouée d'une photo d'élève (taille, format) — message
/// déjà prêt à afficher à l'utilisateur, même convention qu'AppelApiEchoueException.</summary>
public sealed class PhotoInvalideException(string message) : Exception(message);

/// <summary>
/// La photo d'identité des élèves (RAPPORT.md §127.6, lot 5) : normalisée (3:4, 600 × 800, JPEG ≤ 120 Ko), rangée dans la base chiffrée du poste
/// (table <c>photo_eleve</c>) et synchronisée, si bien que la carte imprimée sur un autre poste a la même photo. Les écrans la reçoivent en data URI
/// (<c>data:image/jpeg;base64,…</c>), que <c>CheminFichierEnBitmapConverter</c> et la carte savent afficher.
/// </summary>
public interface IServicePhotoEleve
{
    /// <summary>Normalise la photo choisie (sans rien enregistrer) : l'écran la montre, puis l'enregistre avec l'élève.</summary>
    /// <exception cref="PhotoInvalideException">Taille, format ou dimensions refusés, message prêt à afficher.</exception>
    Task<byte[]> PreparerAsync(Stream contenu, string nomFichierOriginal, CancellationToken ct);

    /// <summary>Pose ou remplace la photo de l'élève. Remplacer une photo existante exige le droit <c>eleve.modifier</c>.</summary>
    Task EnregistrerAsync(Guid eleveId, byte[] jpeg, CancellationToken ct);

    /// <summary>Retire la photo de l'élève (droit <c>eleve.modifier</c>) : la carte retrouve le cadre vide.</summary>
    Task RetirerAsync(Guid eleveId, CancellationToken ct);

    /// <summary>La photo de l'élève en data URI, ou null s'il n'en a pas.</summary>
    Task<string?> ObtenirAsync(Guid eleveId, CancellationToken ct);

    /// <summary>Les photos de plusieurs élèves (une classe), en data URI ; les élèves sans photo sont absents.</summary>
    Task<IReadOnlyDictionary<Guid, string>> ObtenirPlusieursAsync(IReadOnlyCollection<Guid> elevesIds, CancellationToken ct);

    /// <summary>Reprend dans la base les photos laissées en clair dans le dossier <c>photos</c> du poste (avant le lot 5), puis supprime les fichiers.
    /// Rend le nombre de photos reprises.</summary>
    Task<int> ReprendreFichiersAsync(CancellationToken ct);
}
