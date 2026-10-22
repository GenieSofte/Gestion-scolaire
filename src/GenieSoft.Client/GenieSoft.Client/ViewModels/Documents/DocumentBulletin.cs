using System.Collections.Generic;
using System.Globalization;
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

/// <summary>Un texte dont une partie est en gras (légende sous le tableau).</summary>
public sealed record TexteGras(string Debut, string Gras, string Fin);

/// <summary>Une case du bulletin : ☐ ou ☒ et son libellé.</summary>
public sealed record CaseACocher(string Libelle, bool Cochee);

/// <summary>Une ligne du tableau des disciplines, déjà mise en forme (« 27,00 », « — », « NC »).</summary>
public sealed record LigneDocumentBulletin(
    string Discipline, string Coefficient, string Composante1, string Composante2, string Moyenne, RangDocument Rang, string Appreciation)
{
    public const string Vide = "—";

    /// <summary>« NC » : aucune note dans la matière (distinct d'un vrai 0).</summary>
    public const string NonClasse = "NC";

    public bool Composante1Vide => Composante1 == Vide;

    public bool Composante2Vide => Composante2 == Vide;

    public bool MoyenneNonClassee => Moyenne == NonClasse;
}

public sealed record EnteteDocumentBulletin(string? Logo, string LignePays, string LigneDetails, string NomEcole, string AnneeScolaire);

public sealed record IdentiteDocumentBulletin(
    string NomPrenom, string LibelleNaissance, string Naissance, string ProfesseurPrincipal,
    string Classe, string Matricule, string Redoublant,
    string Moyenne, RangDocument Rang, string Effectif);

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
    TexteGras Legende)
{
    public bool MoyennePeriodeConnue => MoyennePeriode != LigneDocumentBulletin.Vide;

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
    IReadOnlyList<CaseACocher> Observations);

public sealed record SignaturesDocumentBulletin(string AppreciationChef, string Fonction, string Nom);

public sealed record PiedDocumentBulletin(string FaitA, string Version, string Page);

/// <summary>La page A4 du bulletin, modèle « Collège / lycée » (maquette PLAN/Bulletin/maquettes/maquette-college-lycee.png,
/// RAPPORT.md §116) : tout est déjà calculé et mis en forme, la vue ne fait que placer les textes.</summary>
public sealed record DocumentBulletin(
    EnteteDocumentBulletin Entete,
    string Titre,
    string SousTitre,
    IdentiteDocumentBulletin Identite,
    TableauDocumentBulletin Tableau,
    BlocsDocumentBulletin Blocs,
    SignaturesDocumentBulletin Signatures,
    PiedDocumentBulletin Pied);
