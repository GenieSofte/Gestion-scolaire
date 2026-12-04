using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.Documents;

/// <summary>Les quatre informations de l'élève sur un reçu.</summary>
public sealed record IdentiteDocumentRecu(string NomEleve, string Matricule, string Classe, string ModePaiement);

/// <summary>Travail 16 : une ligne du reçu, un type de frais réglé par ce paiement (« Scolarité — Trimestre 1 », dû, payé ce jour, reste).</summary>
public sealed record LigneDocumentRecu(string Designation, string Du, string Paye, string Reste);

/// <summary>Ce qu'il faut pour une ligne : le libellé du frais, son dû, ce que ce reçu y a versé et ce qui reste.</summary>
public sealed record LigneEntreeRecu(string Designation, decimal Du, decimal Paye, decimal Reste);

/// <summary>Une moitié de la feuille du reçu : « EXEMPLAIRE ÉCOLE » (gardé par l'école) ou « EXEMPLAIRE PARENT » (remis au parent).</summary>
public sealed record ExemplaireRecu(string Libelle, DocumentRecu Document);

/// <summary>La page du reçu de paiement : une feuille A4 en deux moitiés identiques à découper (RAPPORT.md §158), signée par le seul comptable.
///  (Point 14.5, RAPPORT.md §124) : tout est déjà mis en forme, la vue ne fait que placer les textes.
/// <paramref name="Annule"/> : le reçu a été annulé, la page le dit en rouge. <paramref name="SoldeRestant"/> : « 60 000 FCFA ».</summary>
public sealed record DocumentRecu(
    EnteteDocumentBulletin Entete,
    string Titre,
    string SousTitre,
    string NumeroRecu,
    IdentiteDocumentRecu Identite,
    string Motif,
    string Montant,
    string MontantEnLettres,
    string SoldeRestant,
    bool Annule,
    PiedDocumentBulletin Pied,
    IReadOnlyList<LigneDocumentRecu>? LignesFrais = null,
    string? MentionAnnulation = null)
{
    /// <summary>Les lignes à imprimer : celles des frais, ou à défaut (ancien reçu, une seule ligne) le motif et le montant.</summary>
    public IReadOnlyList<LigneDocumentRecu> Lignes =>
        LignesFrais is { Count: > 0 } lignes ? lignes : [new LigneDocumentRecu(Motif, "—", Montant, "—")];

    /// <summary>Le libellé du signataire unique du reçu.</summary>
    public const string Signataire = "Le Comptable";

    /// <summary>Les deux moitiés de la feuille, tirées du même reçu : elles ne peuvent pas différer.</summary>
    public IReadOnlyList<ExemplaireRecu> Exemplaires => [new("EXEMPLAIRE ÉCOLE", this), new("EXEMPLAIRE PARENT", this)];
}

/// <summary>Ce qu'il faut pour écrire un reçu : le reçu, l'élève, sa classe, le mode de paiement, le solde restant et l'identité de l'établissement.</summary>
public sealed record EntreeDocumentRecu(
    RecuApiDto Recu,
    EleveApiDto? Eleve,
    ClasseApiDto? Classe,
    ModePaiementApiDto? ModePaiement,
    decimal SoldeRestant,
    AnneeScolaireApiDto? Annee,
    EtablissementApiDto Etablissement,
    IReadOnlyList<LigneEntreeRecu>? Lignes = null);

/// <summary>Met en forme la page d'un reçu de paiement : fonction pure. Le nom de l'établissement, son logo, son adresse et son signataire viennent
/// de l'identité de l'établissement (Paramètres › Identité) — plus aucun littéral écrit en dur dans la page.</summary>
public static class ConstructeurDocumentRecu
{
    /// <summary>Motif affiché quand le reçu n'en porte pas.</summary>
    public const string MotifParDefaut = "Frais de scolarité";

    private static readonly CultureInfo Francais = CultureInfo.GetCultureInfo("fr-FR");

    public static DocumentRecu Construire(EntreeDocumentRecu entree)
    {
        var recu = entree.Recu;
        var etablissement = entree.Etablissement;
        var date = recu.DateEmission.ToString("d MMMM yyyy", Francais);

        return new DocumentRecu(
            EnteteEtablissementDocument.Construire(etablissement, entree.Annee?.Libelle ?? "—"),
            "REÇU DE PAIEMENT",
            $"N° {recu.NumeroRecu} · {date}{(recu.Annule ? " · ANNULÉ" : string.Empty)}",
            recu.NumeroRecu,
            new IdentiteDocumentRecu(
                entree.Eleve is { } eleve ? $"{eleve.Prenom.Trim()} {eleve.Nom.Trim()}" : "—",
                EnteteEtablissementDocument.Texte(entree.Eleve?.NumeroMatricule) ?? "—",
                entree.Classe?.Nom ?? "—",
                EnteteEtablissementDocument.Texte(entree.ModePaiement?.Libelle) ?? "—"),
            EnteteEtablissementDocument.Texte(recu.Motif) ?? MotifParDefaut,
            FormaterFcfa(recu.Montant),
            MontantEnLettres(recu.Montant),
            FormaterFcfa(entree.SoldeRestant),
            recu.Annule,
            new PiedDocumentBulletin(
                EnteteEtablissementDocument.FaitA(etablissement, recu.DateEmission.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)),
                $"Reçu n° {recu.NumeroRecu}",
                "Page 1 / 1"),
            entree.Lignes?.Select(l => new LigneDocumentRecu(l.Designation, FormaterFcfa(l.Du), FormaterFcfa(l.Paye), FormaterFcfa(l.Reste))).ToList(),
            recu.Annule
                ? $"Avis d'annulation {GenieSoft.Client.Services.ServiceRecusLocal.NumeroAvisAnnulation(recu.NumeroRecu)} · motif : {EnteteEtablissementDocument.Texte(recu.MotifAnnulation) ?? "non précisé"}"
                : null);
    }

    /// <summary>« 60 000 FCFA » : espace normal comme séparateur de milliers, comme partout dans l'application.</summary>
    public static string FormaterFcfa(decimal montant) =>
        $"{montant.ToString("N0", CultureInfo.InvariantCulture).Replace(",", " ")} FCFA";

    /// <summary>« Soixante mille francs CFA » : la somme écrite en toutes lettres (usage d'un reçu d'argent ; protège contre un chiffre retouché).</summary>
    public static string MontantEnLettres(decimal montant)
    {
        var lettres = NombreEnLettres((long)Math.Round(montant, MidpointRounding.AwayFromZero));
        return $"{char.ToUpper(lettres[0], Francais)}{lettres[1..]} francs CFA";
    }

    private static readonly string[] Unites =
    [
        "zéro", "un", "deux", "trois", "quatre", "cinq", "six", "sept", "huit", "neuf", "dix",
        "onze", "douze", "treize", "quatorze", "quinze", "seize", "dix-sept", "dix-huit", "dix-neuf",
    ];

    private static readonly string[] Dizaines = ["", "", "vingt", "trente", "quarante", "cinquante", "soixante", "soixante", "quatre-vingt", "quatre-vingt"];

    /// <summary>Un entier en toutes lettres, règles françaises (soixante et onze, quatre-vingts, deux cents, mille invariable).</summary>
    public static string NombreEnLettres(long n)
    {
        if (n < 0) return "moins " + NombreEnLettres(-n);
        if (n < 1000) return MoinsDeMille((int)n, finale: true);

        var parties = new List<string>();
        foreach (var (valeur, nom) in new[] { (1_000_000_000L, "milliard"), (1_000_000L, "million") })
        {
            var q = n / valeur;
            if (q == 0) continue;
            parties.Add($"{NombreEnLettres(q)} {nom}{(q > 1 ? "s" : "")}");
            n %= valeur;
        }
        var milliers = (int)(n / 1000);
        if (milliers > 0) parties.Add(milliers == 1 ? "mille" : $"{MoinsDeMille(milliers, finale: false)} mille");
        var reste = (int)(n % 1000);
        if (reste > 0) parties.Add(MoinsDeMille(reste, finale: true));
        return string.Join(' ', parties);
    }

    /// <summary>0 à 999. <paramref name="finale"/> : le nombre termine l'expression, donc « quatre-vingts » et « deux cents » prennent un s.</summary>
    private static string MoinsDeMille(int n, bool finale)
    {
        if (n < 100) return MoinsDeCent(n, finale);
        var centaines = n / 100;
        var reste = n % 100;
        var cent = centaines == 1 ? "cent" : $"{Unites[centaines]} cent{(reste == 0 && finale ? "s" : "")}";
        return reste == 0 ? cent : $"{cent} {MoinsDeCent(reste, finale)}";
    }

    private static string MoinsDeCent(int n, bool finale)
    {
        if (n < 20) return Unites[n];
        var d = n / 10;
        var u = n % 10;
        if (d is 7 or 9) u += 10;
        var dizaine = Dizaines[d];
        if (u == 0) return d == 8 && finale ? "quatre-vingts" : dizaine;
        return u is 1 or 11 && d < 8 ? $"{dizaine} et {Unites[u]}" : $"{dizaine}-{Unites[u]}";
    }

    /// <summary>Le nom de fichier : « recu-rec-2026-000042-aminata-souleymane.pdf » (sans accent ni espace, comme les autres exports).</summary>
    public static string NomFichier(DocumentRecu document, string extension) =>
        ExportDocuments.NommerFichier($"recu {document.NumeroRecu} {document.Identite.NomEleve}", extension);
}
