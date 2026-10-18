using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.Enseignants;

/// <summary>Résultat du contrôle d'un fichier avant dépôt : soit un type de contenu VÉRIFIÉ et un nom nettoyé, soit un message écrit pour l'utilisateur.</summary>
public sealed record ResultatValidationDocument(bool EstValide, string? Message, string? TypeContenu, string? NomFichier)
{
    public static ResultatValidationDocument Refuse(string message) => new(false, message, null, null);
}

/// <summary>Ce que l'utilisateur essayait de faire quand une opération sur un document a échoué : change le vocabulaire du message d'erreur.</summary>
public enum ActionDocument
{
    Deposer,
    Telecharger,
}

/// <summary>
/// Contrôles d'un document d'enseignant SANS écran ni réseau (RAPPORT.md §108) : extension autorisée, taille, signature du fichier, nom nettoyé, et traduction des échecs en messages
/// compréhensibles. Avant, le sélecteur de fichiers n'était pas filtré, le type MIME était deviné par l'extension seule et le fichier entier était lu en mémoire avant de vérifier
/// sa taille. Le serveur reste l'autorité (un contrôle côté poste se contourne) : ces contrôles évitent surtout d'envoyer pour rien un fichier refusé et d'afficher une erreur du serveur.
/// </summary>
public static class ValidationDocumentEnseignant
{
    /// <summary>Doit rester identique à <c>DeposerDocumentEnseignantValidator.TailleMaxOctets</c> et à <c>[RequestSizeLimit]</c> du contrôleur (10 Mo).</summary>
    public const int TailleMaxOctets = 10 * 1024 * 1024;

    /// <summary>Doit rester identique à la longueur maximale du nom de fichier côté serveur (255).</summary>
    public const int LongueurNomMax = 255;

    /// <summary>Nombre d'octets de tête à lire pour reconnaître le format.</summary>
    public const int OctetsDeSignature = 8;

    private const string MessageFormat = "Seuls les fichiers PDF, JPG ou PNG sont acceptés.";

    private static readonly string[] Extensions = [".pdf", ".png", ".jpg", ".jpeg"];

    /// <summary>Contrôle fait AVANT de lire le fichier : extension et taille. Null si le fichier peut être lu.</summary>
    public static string? ValiderAvantLecture(string nomFichier, long tailleOctets)
    {
        var nom = NettoyerNom(nomFichier);
        if (!Extensions.Contains(Path.GetExtension(nom).ToLowerInvariant()))
        {
            return MessageFormat;
        }

        if (tailleOctets <= 0)
        {
            return $"Le fichier « {nom} » est vide.";
        }

        if (tailleOctets > TailleMaxOctets)
        {
            return $"Le fichier « {nom} » ({FormaterTaille(tailleOctets)}) dépasse la taille maximale autorisée (10 Mo).";
        }

        return null;
    }

    /// <summary>Contrôle complet sur le contenu lu : mêmes règles qu'avant lecture, plus la SIGNATURE du fichier. Le type de contenu rendu vient de la signature, jamais du nom.</summary>
    public static ResultatValidationDocument Valider(string nomFichier, byte[] contenu)
    {
        var nom = NettoyerNom(nomFichier);
        var avant = ValiderAvantLecture(nom, contenu.LongLength);
        if (avant is not null)
        {
            return ResultatValidationDocument.Refuse(avant);
        }

        var format = DetecterFormat(contenu);
        if (format is null)
        {
            return ResultatValidationDocument.Refuse($"Le contenu de « {nom} » ne correspond pas à un fichier PDF, JPG ou PNG valide. Vérifiez le fichier choisi.");
        }

        var extension = Path.GetExtension(nom).ToLowerInvariant();
        var coherent = format switch
        {
            "application/pdf" => extension == ".pdf",
            "image/png" => extension == ".png",
            _ => extension is ".jpg" or ".jpeg",
        };
        if (!coherent)
        {
            return ResultatValidationDocument.Refuse($"L'extension de « {nom} » ne correspond pas à son contenu. Choisissez le fichier d'origine.");
        }

        return new ResultatValidationDocument(true, null, format, nom);
    }

    /// <summary>Type de contenu reconnu à la signature (null si le format n'est pas pris en charge).</summary>
    public static string? DetecterFormat(byte[] contenu)
    {
        static bool Commence(byte[] c, params byte[] signature) => c.Length >= signature.Length && c.AsSpan(0, signature.Length).SequenceEqual(signature);

        if (Commence(contenu, (byte)'%', (byte)'P', (byte)'D', (byte)'F', (byte)'-'))
        {
            return "application/pdf";
        }

        if (Commence(contenu, 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A))
        {
            return "image/png";
        }

        if (Commence(contenu, 0xFF, 0xD8, 0xFF))
        {
            return "image/jpeg";
        }

        return null;
    }

    /// <summary>Nom de fichier sans dossier ni caractère de contrôle, au plus <see cref="LongueurNomMax"/> caractères (l'extension est conservée).</summary>
    public static string NettoyerNom(string nomFichier)
    {
        var brut = (nomFichier ?? string.Empty).Replace('\\', '/');
        var nom = Path.GetFileName(brut);
        var propre = new StringBuilder(nom.Length);
        foreach (var c in nom)
        {
            if (!char.IsControl(c))
            {
                propre.Append(c);
            }
        }

        var resultat = propre.ToString().Trim();
        if (resultat.Length <= LongueurNomMax)
        {
            return resultat;
        }

        var extension = Path.GetExtension(resultat);
        return resultat[..(LongueurNomMax - extension.Length)] + extension;
    }

    public static string FormaterTaille(long octets) => octets switch
    {
        < 1024 => $"{octets} o",
        < 1024 * 1024 => $"{octets / 1024.0:0.#} Ko".Replace('.', ','),
        _ => $"{octets / (1024.0 * 1024.0):0.#} Mo".Replace('.', ','),
    };

    /// <summary>Message pour l'utilisateur après l'échec d'une opération sur un document. Jamais le texte brut d'une exception technique ; un message du serveur n'est repris que s'il a été écrit pour l'utilisateur.</summary>
    public static string MessageEchec(Exception exception, ActionDocument action)
    {
        var depot = action == ActionDocument.Deposer;
        switch (exception)
        {
            case HttpRequestException or TaskCanceledException or TimeoutException:
                return depot
                    ? "Ce poste n'est pas connecté au serveur : le document n'a pas été envoyé. Réessayez quand la connexion sera rétablie."
                    : "Ce poste n'est pas connecté au serveur : le document n'a pas pu être téléchargé. Réessayez quand la connexion sera rétablie.";
            case AppelApiEchoueException api:
                return api.CodeHttp switch
                {
                    401 => "Votre session a expiré. Reconnectez-vous, puis réessayez.",
                    403 => depot
                        ? "Vous n'avez pas le droit de déposer un document pour cet enseignant. Demandez à un administrateur de le faire."
                        : "Vous n'avez pas le droit de consulter ce document. Demandez à un administrateur de le faire.",
                    404 => depot
                        ? "Cet enseignant est introuvable sur le serveur. Il n'est peut-être pas encore synchronisé : lancez une synchronisation, puis réessayez."
                        : "Ce document n'existe plus sur le serveur.",
                    413 => "Le fichier dépasse la taille maximale autorisée (10 Mo).",
                    >= 500 => depot
                        ? "Le serveur n'a pas pu enregistrer le document pour l'instant. Réessayez dans un instant."
                        : "Le serveur n'a pas pu fournir le document pour l'instant. Réessayez dans un instant.",
                    _ when MessageDuServeurUtilisable(api.Message) => api.Message,
                    _ => depot ? "Le document n'a pas été accepté par le serveur." : "Le document n'a pas pu être téléchargé.",
                };
            default:
                return depot
                    ? "Le document n'a pas pu être envoyé. Aucune modification n'a été enregistrée. Réessayez."
                    : "Le document n'a pas pu être téléchargé. Réessayez dans un instant.";
        }
    }

    /// <summary>Le message générique de <c>ServiceApiBase</c> (« L'Api a répondu avec une erreur (400). ») n'est pas écrit pour l'utilisateur.</summary>
    private static bool MessageDuServeurUtilisable(string message) =>
        !string.IsNullOrWhiteSpace(message) && !message.StartsWith("L'Api a répondu", StringComparison.Ordinal);
}
