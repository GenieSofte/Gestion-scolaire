using System;
using System.Globalization;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.Documents;

/// <summary>Les quatre informations de l'élève sur un reçu.</summary>
public sealed record IdentiteDocumentRecu(string NomEleve, string Matricule, string Classe, string ModePaiement);

/// <summary>Le signataire de l'établissement sur un reçu : sa fonction et son nom (vide quand l'établissement n'en a pas renseigné).</summary>
public sealed record SignaturesDocumentRecu(string Fonction, string Nom);

/// <summary>La page du reçu de paiement (Point 14.5, RAPPORT.md §124) : tout est déjà mis en forme, la vue ne fait que placer les textes.
/// <paramref name="Annule"/> : le reçu a été annulé, la page le dit en rouge. <paramref name="SoldeRestant"/> : « 60 000 FCFA ».</summary>
public sealed record DocumentRecu(
    EnteteDocumentBulletin Entete,
    string Titre,
    string SousTitre,
    string NumeroRecu,
    IdentiteDocumentRecu Identite,
    string Motif,
    string Montant,
    string SoldeRestant,
    bool Annule,
    SignaturesDocumentRecu Signatures,
    PiedDocumentBulletin Pied);

/// <summary>Ce qu'il faut pour écrire un reçu : le reçu, l'élève, sa classe, le mode de paiement, le solde restant et l'identité de l'établissement.</summary>
public sealed record EntreeDocumentRecu(
    RecuApiDto Recu,
    EleveApiDto? Eleve,
    ClasseApiDto? Classe,
    ModePaiementApiDto? ModePaiement,
    decimal SoldeRestant,
    AnneeScolaireApiDto? Annee,
    EtablissementApiDto Etablissement);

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
        var (fonction, nom) = EnteteEtablissementDocument.Signataire(etablissement);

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
            FormaterFcfa(entree.SoldeRestant),
            recu.Annule,
            new SignaturesDocumentRecu(fonction, nom),
            new PiedDocumentBulletin(
                EnteteEtablissementDocument.FaitA(etablissement, recu.DateEmission.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)),
                $"Reçu n° {recu.NumeroRecu}",
                "Page 1 / 1"));
    }

    /// <summary>« 60 000 FCFA » : espace normal comme séparateur de milliers, comme partout dans l'application.</summary>
    public static string FormaterFcfa(decimal montant) =>
        $"{montant.ToString("N0", CultureInfo.InvariantCulture).Replace(",", " ")} FCFA";

    /// <summary>Le nom de fichier : « recu-rec-2026-000042-aminata-souleymane.pdf » (sans accent ni espace, comme les autres exports).</summary>
    public static string NomFichier(DocumentRecu document, string extension) =>
        ExportDocuments.NommerFichier($"recu {document.NumeroRecu} {document.Identite.NomEleve}", extension);
}
