using System.Text;

namespace GenieSoft.Domain.Regles;

/// <summary>Ce qu'un document d'enseignant (diplôme, contrat…) doit être pour être accepté : un PDF, un JPEG ou un PNG reconnu à son
/// CONTENU, de 10 Mo au plus, sous un nom de fichier nettoyé. Mêmes règles que ValidationDocumentEnseignant sur le poste, appliquées
/// ici par le serveur, qui ne croit plus sur parole le type annoncé par l'envoi (2026-10-27).</summary>
public static class ReglesDocumentEnseignant
{
    public const int TailleMaxOctets = 10 * 1024 * 1024;
    public const int LongueurNomMax = 255;

    /// <summary>Travail 13c : espace de documents par école (2 Go), pour qu'une école ne remplisse pas le disque de toutes les autres.</summary>
    public const long QuotaParEcoleOctets = 2L * 1024 * 1024 * 1024;

    /// <summary>Taille lisible (« 1,8 Go », « 350 Mo »).</summary>
    public static string TailleLisible(long octets) => octets >= 1024L * 1024 * 1024
        ? (octets / (1024d * 1024 * 1024)).ToString("0.#", System.Globalization.CultureInfo.GetCultureInfo("fr-FR")) + " Go"
        : octets >= 1024L * 1024
            ? (octets / (1024d * 1024)).ToString("0.#", System.Globalization.CultureInfo.GetCultureInfo("fr-FR")) + " Mo"
            : Math.Max(1, Math.Ceiling(octets / 1024d)).ToString("0", System.Globalization.CultureInfo.GetCultureInfo("fr-FR")) + " Ko";

    /// <summary>Refus clair quand le dépôt dépasserait l'espace de l'école ; null s'il passe.</summary>
    public static string? MessageQuotaDepasse(long dejaUtilise, long ajout, long quota = QuotaParEcoleOctets) =>
        dejaUtilise + ajout <= quota ? null
        : $"L'espace de votre école est plein ({TailleLisible(dejaUtilise)} sur {TailleLisible(quota)}) : supprimez d'anciens documents ou contactez le support.";

    /// <summary>Type de contenu reconnu à la signature des premiers octets ; null si ce n'est ni un PDF, ni un PNG, ni un JPEG.</summary>
    public static string? DetecterFormat(ReadOnlySpan<byte> contenu)
    {
        if (contenu.StartsWith("%PDF-"u8)) return "application/pdf";
        if (contenu.StartsWith((ReadOnlySpan<byte>)[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A])) return "image/png";
        if (contenu.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xD8, 0xFF])) return "image/jpeg";
        return null;
    }

    /// <summary>Vrai si l'extension du nom correspond au format reconnu (.jpg et .jpeg pour un JPEG).</summary>
    public static bool ExtensionCorrespond(string nomFichier, string format)
    {
        var extension = Path.GetExtension(nomFichier).ToLowerInvariant();
        return format switch
        {
            "application/pdf" => extension == ".pdf",
            "image/png" => extension == ".png",
            _ => extension is ".jpg" or ".jpeg",
        };
    }

    /// <summary>Le nom seul (aucun dossier, qu'il vienne de Windows ou d'ailleurs), sans caractère de contrôle ni espaces aux bords,
    /// raccourci à <see cref="LongueurNomMax"/> caractères en gardant l'extension.</summary>
    public static string NettoyerNom(string? nomFichier)
    {
        var nom = Path.GetFileName((nomFichier ?? string.Empty).Replace('\\', '/'));
        var propre = new StringBuilder(nom.Length);
        foreach (var c in nom)
        {
            if (!char.IsControl(c)) propre.Append(c);
        }

        var resultat = propre.ToString().Trim();
        if (resultat.Length <= LongueurNomMax) return resultat;

        var extension = Path.GetExtension(resultat);
        return resultat[..(LongueurNomMax - extension.Length)] + extension;
    }
}
