using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using GenieSoft.Domain.Bulletins;
using GenieSoft.Domain.Regles;

namespace GenieSoft.Client.ViewModels.Documents;

/// <summary>Rang écrit comme sur le papier : le nombre, puis « er », « re » ou « e » en exposant (« 20ᵉ »).</summary>
public sealed record RangDocument(string Nombre, string Suffixe, bool ExAequo)
{
    public static readonly RangDocument Aucun = new("—", string.Empty, false);

    /// <summary>Pas de rang (conduite, matière non classée) : « — » centré et pâle, comme une case vide.</summary>
    public bool EstAucun => Nombre == Aucun.Nombre;

    public static RangDocument Depuis(Rang? rang, string? sexe)
    {
        if (rang is not { } r)
        {
            return Aucun;
        }

        var texte = ReglesClassement.FormaterRang(r.Valeur, sexe);
        var chiffres = r.Valeur.ToString(CultureInfo.InvariantCulture);
        return new RangDocument(chiffres, texte[chiffres.Length..], r.ExAequo);
    }
}

/// <summary>Un texte avec un nombre ordinal en exposant au milieu (« Calculée à la fin du 2ᵉ semestre »).</summary>
public sealed record TexteExposant(string Avant, string Nombre = "", string Exposant = "", string Apres = "");

/// <summary>Une case du bulletin : ☐ ou ☒ et son libellé.</summary>
public sealed record CaseACocher(string Libelle, bool Cochee);

/// <summary>Une ligne du tableau des disciplines, déjà mise en forme (« 27,00 », « — », « NC »).
/// <paramref name="Points"/> : moyenne × coefficient (« 7,00 »), pour la mise en page « Formation professionnelle ».</summary>
public sealed record LigneDocumentBulletin(
    string Discipline, string Coefficient, string Composante1, string Composante2, string Moyenne, RangDocument Rang, string Appreciation,
    string Points = "")
{
    public const string Vide = "—";

    /// <summary>« NC » : aucune note dans la matière (distinct d'un vrai 0).</summary>
    public const string NonClasse = "NC";

    /// <summary>Une ligne sans aucun texte, pour combler le tableau sous les matières (RAPPORT.md §239).</summary>
    public static readonly LigneDocumentBulletin Blanche =
        new(string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, new RangDocument(string.Empty, string.Empty, false), string.Empty);

    public bool Composante1Vide => Composante1 == Vide;

    public bool Composante2Vide => Composante2 == Vide;

    public bool MoyenneNonClassee => Moyenne == NonClasse;
}

/// <summary>En-tête de la page. <paramref name="LignePays"/> : l'intitulé de l'État en majuscules (mentions officielles de l'école,
/// RAPPORT.md §127.10), vide s'il n'est pas renseigné ; <paramref name="LigneDevise"/> : la devise nationale ; <paramref name="LigneTutelle"/> :
/// « ministère · direction régionale ». <paramref name="LignesEntete"/> : les lignes du modèle (organisme de tutelle, type d'établissement…),
/// écrites au-dessus du nom de l'école dans la mise en page « Formation professionnelle » — à défaut, <paramref name="LignesOfficielles"/>
/// (intitulé, ministère de l'enseignement professionnel, direction régionale) ; <paramref name="LigneAgrement"/> : « Agrément n° … ».
/// Le bulletin écrit une information par ligne (RAPPORT.md §238) : <paramref name="LigneMinistere"/>, <paramref name="LigneDirection"/>,
/// puis <paramref name="LignesCoordonnees"/> (lieu, téléphone : RAPPORT.md §239) ; le reçu et le certificat gardent leurs lignes groupées.</summary>
public sealed record EnteteDocumentBulletin(
    string? Logo, string LignePays, string LigneDetails, string NomEcole, string AnneeScolaire,
    IReadOnlyList<string>? LignesEntete = null, string LigneAgrement = "",
    string LigneDevise = "", string LigneTutelle = "", IReadOnlyList<string>? LignesOfficielles = null,
    string LigneMinistere = "", string LigneDirection = "", IReadOnlyList<string>? LignesCoordonnees = null)
{
    public IReadOnlyList<string> Lignes => LignesEntete is { Count: > 0 } ? LignesEntete : LignesOfficielles ?? [];

    public IReadOnlyList<string> Coordonnees => LignesCoordonnees ?? [];

    public bool AUneLigneAgrement => LigneAgrement.Length > 0;

    public bool AUneLignePays => LignePays.Length > 0;

    public bool AUneLigneDevise => LigneDevise.Length > 0;

    public bool AUneLigneTutelle => LigneTutelle.Length > 0;
}

public sealed record IdentiteDocumentBulletin(
    string NomPrenom, string LibelleNaissance, string Naissance, string ProfesseurPrincipal,
    string Classe, string Matricule, string Redoublant,
    string Moyenne, RangDocument Rang, string Effectif,
    string Nom = "", string Prenom = "", string Periode = "");

public sealed record TableauDocumentBulletin(
    string LibelleComposante1,
    string LibelleComposante2,
    string SousTitreNotes,
    IReadOnlyList<LigneDocumentBulletin> Lignes,
    string TotalCoefficients,
    string TotalPoints,
    string LibelleMoyennePeriode,
    string MoyennePeriode,
    RangDocument Rang,
    string Effectif,
    string MoyenneClasse,
    string PlusForte,
    string PlusFaible,
    string MoyenneAnnuelle,
    TexteExposant NoteAnnuelle,
    string LibelleMoyenneAnnuelle = "MOYENNE ANNUELLE",
    string FormulePeriode = "",
    string FormuleAnnuelle = "",
    LigneDocumentBulletin? Conduite = null)
{
    /// <summary>Vrai quand l'école donne une note de conduite par défaut : la ligne grisée « CONDUITE » s'affiche au-dessus du TOTAL.</summary>
    public bool AUneConduite => Conduite is not null;

    /// <summary>Les lignes de la page : les matières, puis plus de lignes vides qu'une page A4 n'en contient. La page n'en montre que
    /// ce qui tient jusqu'aux blocs du bas, comme un bulletin imprimé (PanneauLignesRemplies, RAPPORT.md §239).</summary>
    public IReadOnlyList<LigneDocumentBulletin> LignesEtVides => [.. Lignes, .. Enumerable.Repeat(LigneDocumentBulletin.Blanche, 30)];

    public bool MoyennePeriodeConnue => MoyennePeriode != LigneDocumentBulletin.Vide;

    /// <summary>« MOYENNE SEMESTRIELLE » : le libellé de la moyenne de la période sans son sigle (« (MS2) »), pour l'encadré de l'identité.</summary>
    public string LibelleMoyennePeriodeCourt =>
        LibelleMoyennePeriode.IndexOf(" (", System.StringComparison.Ordinal) is var i and > 0 ? LibelleMoyennePeriode[..i] : LibelleMoyennePeriode;

    public bool MoyenneClasseConnue => MoyenneClasse != LigneDocumentBulletin.Vide;

    public bool MoyenneAnnuelleConnue => MoyenneAnnuelle != LigneDocumentBulletin.Vide;

    /// <summary>Suite de « Rang : 4ᵉ sur 6 » : « élèves classés », ou « élève classé » pour un seul.</summary>
    public string SuiteEffectif => Effectif == "1" ? " élève classé" : " élèves classés";
}

public sealed record BlocsDocumentBulletin(
    IReadOnlyList<CaseACocher> ConduiteGauche,
    IReadOnlyList<CaseACocher> ConduiteDroite,
    IReadOnlyList<CaseACocher> HonneurGauche,
    IReadOnlyList<CaseACocher> HonneurDroite,
    IReadOnlyList<CaseACocher> Travail,
    string Absences,
    string AbsencesJustifiees,
    string Retards,
    IReadOnlyList<CaseACocher> Observations)
{
    /// <summary>Toutes les cases « Conduite » sur une seule ligne (mise en page « Formation professionnelle »).</summary>
    public IReadOnlyList<CaseACocher> ConduiteComplete => [.. ConduiteGauche, .. ConduiteDroite];
}

public sealed record SignaturesDocumentBulletin(string AppreciationChef, string Fonction, string Nom, string? Signature = null, string? Cachet = null)
{
    /// <summary>Signature et cachet numériques posés sur la page (RAPPORT.md §149) ; sinon, les zones restent à signer et tamponner à la main.</summary>
    public bool ASignature => Signature is not null;

    public bool ACachet => Cachet is not null;
}

public sealed record PiedDocumentBulletin(string FaitA, string Version, string Page);

/// <summary>La page A4 du bulletin (RAPPORT.md §116, §119) : tout est déjà calculé et mis en forme, la vue ne fait que placer les
/// textes. <paramref name="Disposition"/> choisit la maquette : « Collège / lycée » (PLAN/Bulletin/maquettes/maquette-college-lycee.png)
/// ou « Formation professionnelle » (maquette-formation-pro.png).</summary>
public sealed record DocumentBulletin(
    EnteteDocumentBulletin Entete,
    string Titre,
    string SousTitre,
    IdentiteDocumentBulletin Identite,
    TableauDocumentBulletin Tableau,
    BlocsDocumentBulletin Blocs,
    SignaturesDocumentBulletin Signatures,
    PiedDocumentBulletin Pied,
    DispositionBulletin Disposition = DispositionBulletin.CollegeLycee)
{
    public bool EstProfessionnel => Disposition == DispositionBulletin.Professionnelle;

    public bool EstCollege => !EstProfessionnel;
}
