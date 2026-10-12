using System.Collections.Concurrent;

namespace GenieSoft.Client.Data;

/// <summary>
/// Génère un identifiant d'appareil (GUID) une seule fois par poste et le
/// persiste dans un fichier texte simple à côté de la base locale. Ce même
/// identifiant est désormais aussi celui de la ligne Appareil enregistrée
/// côté serveur (voir MoteurSynchronisation.SynchroniserAsync, qui appelle
/// POST /api/appareils avec cet id à chaque cycle, de façon idempotente) —
/// un appareil physique garde ainsi une seule identité cohérente partout
/// (push/pull, tag des conflits, enregistrement, journal de synchro).
/// L'écriture est atomique (fichier temporaire puis remplacement) et un
/// échec d'écriture ne lève pas : l'identifiant est alors gardé en mémoire
/// pour la durée du processus.
/// </summary>
public static class GestionnaireAppareil
{
    private const string NomFichier = "appareil-id.txt";

    private static readonly ConcurrentDictionary<string, Guid> EnMemoire = new();

    public static Guid ObtenirOuGenererId(string dossier)
    {
        var chemin = Path.Combine(dossier, NomFichier);

        try
        {
            if (File.Exists(chemin) && Guid.TryParse(File.ReadAllText(chemin).Trim(), out var idExistant))
            {
                return idExistant;
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Lecture impossible : on retombe sur l'identifiant mémorisé / généré.
        }

        var nouvelId = EnMemoire.GetOrAdd(dossier, _ => Guid.NewGuid());
        var temporaire = chemin + ".tmp";
        try
        {
            File.WriteAllText(temporaire, nouvelId.ToString());
            File.Move(temporaire, chemin, overwrite: true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            try
            {
                if (File.Exists(temporaire))
                {
                    File.Delete(temporaire);
                }
            }
            catch (Exception nettoyage) when (nettoyage is IOException or UnauthorizedAccessException)
            {
            }
        }

        return nouvelId;
    }
}
