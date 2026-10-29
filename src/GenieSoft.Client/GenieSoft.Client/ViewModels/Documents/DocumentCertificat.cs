using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.Documents;

/// <summary>Un morceau de phrase, éventuellement en gras (le nom de l'élève, son matricule, la classe…).</summary>
public sealed record SegmentTexte(string Texte, bool Gras = false);

/// <summary>Un paragraphe du certificat : des morceaux de phrase mis bout à bout.</summary>
public sealed record ParagrapheCertificat(IReadOnlyList<SegmentTexte> Segments)
{
    /// <summary>Le paragraphe sans mise en forme.</summary>
    public string Texte => string.Concat(Segments.Select(s => s.Texte));
}

/// <summary>La page du certificat de scolarité (Point 14.4, RAPPORT.md §124) : un en-tête, un titre, quelques paragraphes de certification,
/// la signature du chef d'établissement et l'emplacement du cachet. Tout est déjà écrit : la vue ne fait que placer les textes.</summary>
public sealed record DocumentCertificat(
    EnteteDocumentBulletin Entete,
    string Titre,
    string SousTitre,
    string NomEleve,
    IReadOnlyList<ParagrapheCertificat> Paragraphes,
    string Fonction,
    string Nom,
    PiedDocumentBulletin Pied,
    string? Signature = null,
    string? Cachet = null)
{
    public bool AUnSousTitre => SousTitre.Length > 0;

    /// <summary>Signature et cachet numériques (RAPPORT.md §149) ; sinon, les zones restent à signer et tamponner à la main.</summary>
    public bool ASignature => Signature is not null;

    public bool ACachet => Cachet is not null;
}

/// <summary>Ce qu'il faut pour écrire un certificat : l'élève, sa classe (si elle est connue), l'année scolaire, l'identité de l'établissement et la date.</summary>
public sealed record EntreeDocumentCertificat(
    EleveApiDto Eleve,
    ClasseApiDto? Classe,
    AnneeScolaireApiDto? Annee,
    EtablissementApiDto Etablissement,
    DateTime DateDocument,
    VisuelsCarte? Visuels = null);

/// <summary>Écrit le certificat de scolarité d'un élève : fonction pure. Le signataire, le nom de l'établissement, la ville et l'année scolaire viennent
/// de l'identité de l'établissement et des inscriptions — plus aucun nom ni date écrit en dur dans la page. Les accords (né/née, inscrit/inscrite)
/// suivent le sexe de l'élève ; sans sexe renseigné, la forme neutre « né(e) », « inscrit(e) ».</summary>
public static class ConstructeurDocumentCertificat
{
    private static readonly CultureInfo Francais = CultureInfo.GetCultureInfo("fr-FR");

    public static DocumentCertificat Construire(EntreeDocumentCertificat entree)
    {
        var eleve = entree.Eleve;
        var etablissement = entree.Etablissement;
        var sexe = EnteteEtablissementDocument.Texte(eleve.Sexe);
        var feminin = string.Equals(sexe, "F", StringComparison.OrdinalIgnoreCase);
        var masculin = string.Equals(sexe, "M", StringComparison.OrdinalIgnoreCase);
        string Accord(string m, string f, string neutre) => feminin ? f : masculin ? m : neutre;

        var annee = entree.Annee?.Libelle;
        var nomEleve = $"{eleve.Nom.Trim().ToUpper(Francais)} {eleve.Prenom.Trim()}";
        var (fonction, nom) = EnteteEtablissementDocument.Signataire(etablissement);
        var fonctionPhrase = EnteteEtablissementDocument.Texte(etablissement.FonctionSignataire) ?? "Chef d'établissement";
        var date = entree.DateDocument.ToString("d MMMM yyyy", Francais);

        var paragraphes = new List<ParagrapheCertificat>
        {
            nom.Length > 0
                ? Para(Seg("Je soussigné(e), "), Seg(nom, true), Seg($", {fonctionPhrase} de "), Seg(etablissement.Nom.Trim(), true), Seg(", certifie que :"))
                : Para(Seg($"{Article(fonctionPhrase)}{fonctionPhrase} de "), Seg(etablissement.Nom.Trim(), true), Seg(" certifie que :")),
            Para(Seg(nomEleve, true), Seg(", matricule "), Seg(EnteteEtablissementDocument.Texte(eleve.NumeroMatricule) ?? "—", true), Seg(",")),
        };

        if (eleve.DateNaissance is { } naissance)
        {
            var segments = new List<SegmentTexte>
            {
                Seg($"{Accord("né", "née", "né(e)")} le "),
                Seg(naissance.ToString("d MMMM yyyy", Francais), true),
            };
            if (EnteteEtablissementDocument.Texte(eleve.LieuNaissance) is { } lieu)
            {
                segments.Add(Seg(" à "));
                segments.Add(Seg(lieu, true));
            }

            segments.Add(Seg(","));
            paragraphes.Add(new ParagrapheCertificat(segments));
        }

        var inscription = new List<SegmentTexte> { Seg($"{Accord("est régulièrement inscrit", "est régulièrement inscrite", "est régulièrement inscrit(e)")} dans notre établissement") };
        if (entree.Classe is { } classe)
        {
            inscription.Add(Seg(", en classe de "));
            inscription.Add(Seg(classe.Nom.Trim(), true));
        }

        if (annee is not null)
        {
            inscription.Add(Seg(", au titre de l'année scolaire "));
            inscription.Add(Seg(annee, true));
        }

        inscription.Add(Seg("."));
        paragraphes.Add(new ParagrapheCertificat(inscription));

        paragraphes.Add(Para(Seg("En foi de quoi, le présent certificat lui est délivré pour servir et valoir ce que de droit.")));
        paragraphes.Add(Para(Seg($"{EnteteEtablissementDocument.FaitA(etablissement, date)}.")));

        return new DocumentCertificat(
            EnteteEtablissementDocument.Construire(etablissement, annee ?? "—"),
            "CERTIFICAT DE SCOLARITÉ",
            annee is null ? string.Empty : $"Année scolaire {annee}",
            nomEleve,
            paragraphes,
            fonction,
            nom,
            new PiedDocumentBulletin(etablissement.Nom.Trim(), string.Empty, "Page 1 / 1"),
            etablissement.SignatureNumeriqueCarte ? entree.Visuels?.Signature : null,
            etablissement.SignatureNumeriqueCarte ? entree.Visuels?.Cachet : null);
    }

    /// <summary>Le nom de fichier : « certificat-de-scolarite-souley-ibrahim-2025-2026.pdf » (sans accent ni espace, comme les autres exports).</summary>
    public static string NomFichier(DocumentCertificat document, string extension) =>
        ExportDocuments.NommerFichier($"certificat de scolarité {document.NomEleve} {document.SousTitre}", extension);

    private static SegmentTexte Seg(string texte, bool gras = false) => new(texte, gras);

    private static ParagrapheCertificat Para(params SegmentTexte[] segments) => new(segments);

    /// <summary>« Le » devant une fonction sans article (« Directeur » → « Le Directeur ») ; rien devant « La Directrice », « Le Proviseur », « L'économe ».</summary>
    private static string Article(string fonction) =>
        fonction.StartsWith("le ", StringComparison.OrdinalIgnoreCase)
        || fonction.StartsWith("la ", StringComparison.OrdinalIgnoreCase)
        || fonction.StartsWith("l'", StringComparison.OrdinalIgnoreCase)
        || fonction.StartsWith("l’", StringComparison.OrdinalIgnoreCase)
            ? string.Empty
            : "Le ";
}
