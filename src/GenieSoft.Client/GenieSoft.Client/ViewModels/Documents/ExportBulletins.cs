using System.Collections.Generic;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.Documents;

/// <summary>Format d'un export de bulletins (RAPPORT.md §117).</summary>
public enum FormatExportBulletin
{
    /// <summary>La page A4 de l'écran, à l'identique : à imprimer ou à envoyer.</summary>
    Pdf,

    /// <summary>La même page refaite en tableaux Word (.docx) : modifiable avant l'impression.</summary>
    Word,

    /// <summary>La page en image PNG à 300 ppp (carte scolaire, RAPPORT.md §127.6-G) : pour une imprimante à cartes ou un document.</summary>
    Image,

    /// <summary>Plusieurs images PNG à 300 ppp dans une archive ZIP (cartes d'une classe, RAPPORT.md §127.6-G, lot 3).</summary>
    Archive,
}

/// <summary>Un export prêt à écrire (RAPPORT.md §117) : les pages A4 (une par élève), le nom de fichier proposé, le titre rangé
/// dans les propriétés du fichier, et ce que dira la confirmation. <paramref name="ElevesAbsents"/> : élèves de la classe
/// dont le bulletin n'a pas pu être refait (désinscrits) ; la confirmation les nomme.</summary>
public sealed record ExportBulletins(
    FormatExportBulletin Format,
    IReadOnlyList<DocumentBulletin> Pages,
    string NomFichier,
    string Titre,
    string Sujet,
    IReadOnlyList<string> ElevesAbsents,
    IReadOnlyList<string>? ElevesBloquesImpaye = null)
{
    /// <summary>Extension du fichier, sans le point.</summary>
    public string Extension => Format == FormatExportBulletin.Pdf ? "pdf" : "docx";

    /// <summary>« Le bulletin de SOULEY Ibrahim est enregistré : bulletin-….pdf. », ou « Les 28 bulletins de 6ème A sont
    /// enregistrés : … », complété des élèves absents de l'export.</summary>
    public string MessageConfirmation(string nomFichier) =>
        AvecElevesAbsents($"{Sujet} {(Pages.Count > 1 ? "sont enregistrés" : "est enregistré")} : {nomFichier}.");

    /// <summary>« Le bulletin de SOULEY Ibrahim est ouvert dans votre lecteur PDF : lancez l'impression depuis ce lecteur (Ctrl+P). »
    /// L'application ne parle pas à l'imprimante : le lecteur PDF du système s'en charge (RAPPORT.md §122).</summary>
    public string MessageImpression() => AvecElevesAbsents(
        $"{Sujet} {(Pages.Count > 1 ? "sont ouverts" : "est ouvert")} dans votre lecteur PDF : lancez l'impression depuis ce lecteur (Ctrl+P).");

    private string AvecElevesAbsents(string message) => AvecElevesBloques(ElevesAbsents.Count switch
    {
        0 => message,
        1 => $"{message} {ElevesAbsents[0]} n'y figure pas : cet élève n'est plus inscrit dans la classe.",
        _ => $"{message} {ElevesAbsents.Count} élèves n'y figurent pas, car ils ne sont plus inscrits dans la classe : "
             + $"{string.Join(", ", ElevesAbsents)}.",
    });

    /// <summary>Blocage du bulletin en cas d'impayé (RAPPORT.md §137) : les élèves retirés de l'export, avec le montant échu.</summary>
    private string AvecElevesBloques(string message) => (ElevesBloquesImpaye?.Count ?? 0) switch
    {
        0 => message,
        1 => $"{message} Le bulletin de {ElevesBloquesImpaye![0]} n'y figure pas : des échéances échues restent à régler.",
        var n => $"{message} {n} bulletins n'y figurent pas, car des échéances échues restent à régler : {string.Join(", ", ElevesBloquesImpaye!)}.",
    };

    /// <summary>Le bulletin d'un seul élève : « bulletin-souley-ibrahim-semestre-1-2025-2026.pdf ».</summary>
    public static ExportBulletins PourEleve(FormatExportBulletin format, DocumentBulletin page, string periode)
    {
        var eleve = page.Identite.NomPrenom;
        var annee = page.Entete.AnneeScolaire;
        return new ExportBulletins(
            format,
            [page],
            NommerFichier(format, "bulletin", eleve, periode, annee),
            $"Bulletin de {eleve} — {page.Identite.Classe} — {Periode(periode, page)} {annee}",
            $"Le bulletin de {eleve}",
            []);
    }

    /// <summary>Les bulletins de toute une classe, un élève par page : « bulletins-6eme-a-semestre-1-2025-2026.pdf ».</summary>
    public static ExportBulletins PourClasse(FormatExportBulletin format, PagesBulletinsClasse classe)
    {
        var premiere = classe.Pages[0];
        var annee = premiere.Entete.AnneeScolaire;
        return new ExportBulletins(
            format,
            classe.Pages,
            NommerFichier(format, "bulletins", classe.Classe, classe.Periode, annee),
            $"Bulletins de {classe.Classe} — {Periode(classe.Periode, premiere)} {annee}",
            classe.Pages.Count > 1 ? $"Les {classe.Pages.Count} bulletins de {classe.Classe}" : $"Le bulletin de {classe.Classe}",
            classe.ElevesNonRecalcules,
            classe.ElevesBloquesImpaye);
    }

    private static string Periode(string periode, DocumentBulletin page) =>
        string.IsNullOrWhiteSpace(periode) ? page.SousTitre : periode.Trim();

    /// <summary>Nom de fichier sans accent ni espace (même convention que les autres exports de l'application), accepté par
    /// tous les systèmes et les messageries.</summary>
    private static string NommerFichier(FormatExportBulletin format, params string[] parties) =>
        ExportDocuments.NommerFichier(string.Join(' ', parties), format == FormatExportBulletin.Pdf ? "pdf" : "docx");
}

/// <summary>Ce qu'un écran fait voir pendant et après un export : l'avancement, puis la confirmation ou l'échec (RAPPORT.md
/// §117). L'enregistrement lui-même (choix du fichier, écriture) vit dans le code-behind, comme les autres exports.</summary>
public interface ISuiviExportBulletins
{
    /// <summary>« Création du PDF : page 12 sur 28… » ; null quand l'export est fini.</summary>
    void SignalerAvancement(string? avancement);

    void ConfirmerExport(string message);

    void SignalerEchecExport(string message);
}
