using System.Globalization;
using System.Text;

namespace GenieSoft.Client.ViewModels.Documents;

/// <summary>Un export prêt à écrire d'un document d'une seule page — reçu de paiement ou certificat de scolarité (RAPPORT.md §124) : PDF (la
/// page de l'écran, à l'identique) ou Word (la même page refaite en tableaux). C'est le pendant, pour ces documents, de
/// <see cref="ExportBulletins"/> : même moteur, même format de fichier, mêmes messages.</summary>
public abstract record ExportDocument(FormatExportBulletin Format, string NomFichier, string Titre, string Sujet)
{
    /// <summary>Extension du fichier, sans le point.</summary>
    public string Extension => Format == FormatExportBulletin.Pdf ? "pdf" : "docx";

    /// <summary>« Le reçu n° REC-… est enregistré : recu-….pdf. »</summary>
    public string MessageConfirmation(string nomFichier) => $"{Sujet} est enregistré : {nomFichier}.";

    /// <summary>« Le reçu n° REC-… est ouvert dans votre lecteur PDF : lancez l'impression depuis ce lecteur (Ctrl+P). »</summary>
    public string MessageImpression() => $"{Sujet} est ouvert dans votre lecteur PDF : lancez l'impression depuis ce lecteur (Ctrl+P).";
}

/// <summary>L'export d'un reçu de paiement.</summary>
public sealed record ExportRecu(FormatExportBulletin Format, DocumentRecu Document, string NomFichier, string Titre, string Sujet)
    : ExportDocument(Format, NomFichier, Titre, Sujet);

/// <summary>L'export d'un certificat de scolarité.</summary>
public sealed record ExportCertificat(FormatExportBulletin Format, DocumentCertificat Document, string NomFichier, string Titre, string Sujet)
    : ExportDocument(Format, NomFichier, Titre, Sujet);

public static class ExportDocuments
{
    public static ExportRecu PourRecu(FormatExportBulletin format, DocumentRecu recu) => new(
        format,
        recu,
        ConstructeurDocumentRecu.NomFichier(recu, format == FormatExportBulletin.Pdf ? "pdf" : "docx"),
        $"Reçu de paiement n° {recu.NumeroRecu} — {recu.Identite.NomEleve}",
        $"Le reçu n° {recu.NumeroRecu}");

    public static ExportCertificat PourCertificat(FormatExportBulletin format, DocumentCertificat certificat) => new(
        format,
        certificat,
        ConstructeurDocumentCertificat.NomFichier(certificat, format == FormatExportBulletin.Pdf ? "pdf" : "docx"),
        $"Certificat de scolarité — {certificat.NomEleve}",
        $"Le certificat de scolarité de {certificat.NomEleve}");

    /// <summary>Nom de fichier sans accent ni espace (même convention que les autres exports de l'application), accepté par tous les
    /// systèmes et les messageries : « bulletin-souley-ibrahim.pdf ». Un texte sans lettre ni chiffre donne « bulletins ».</summary>
    public static string NommerFichier(string texte, string extension)
    {
        var builder = new StringBuilder();
        foreach (var caractere in texte.Normalize(NormalizationForm.FormD).ToLowerInvariant())
        {
            if (CharUnicodeInfo.GetUnicodeCategory(caractere) == UnicodeCategory.NonSpacingMark) continue;
            if (char.IsAsciiLetterOrDigit(caractere)) builder.Append(caractere);
            else if (builder.Length > 0 && builder[^1] != '-') builder.Append('-');
        }

        var nom = builder.ToString().Trim('-');
        return $"{(nom.Length > 0 ? nom : "bulletins")}.{extension}";
    }
}
