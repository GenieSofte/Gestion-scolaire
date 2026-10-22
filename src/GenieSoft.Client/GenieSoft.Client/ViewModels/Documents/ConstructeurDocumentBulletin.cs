using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Bulletins;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Regles;

namespace GenieSoft.Client.ViewModels.Documents;

/// <summary>Ce qu'il faut pour écrire la page d'un élève : le calcul de sa classe et son identité.
/// <paramref name="DateDocument"/> : date écrite dans « Fait à …, le … ».</summary>
public sealed record EntreeDocumentBulletin(
    ApercuBulletinClasse Apercu,
    Guid EleveId,
    EleveApiDto? Eleve,
    ClasseApiDto? Classe,
    PeriodeNotationApiDto? Periode,
    AnneeScolaireApiDto? Annee,
    EtablissementApiDto Etablissement,
    EnseignantApiDto? ProfesseurPrincipal,
    int Version,
    string? CommentaireDirection,
    string? Decision,
    DateTime DateDocument);

/// <summary>Met en forme la page A4 d'un élève (RAPPORT.md §116), au modèle « Collège / lycée » de la maquette validée :
/// fonction pure, tous les nombres viennent du moteur du Domaine (<see cref="MoteurBulletin"/>), arrondis seulement ici.</summary>
public static class ConstructeurDocumentBulletin
{
    /// <summary>Le Niger est aujourd'hui le seul pays proposé à la création d'un établissement (<c>AmorcageViewModel</c>).</summary>
    public const string LignePays = "RÉPUBLIQUE DU NIGER";

    private static readonly CultureInfo Francais = CultureInfo.GetCultureInfo("fr-FR");

    private static readonly string[] Ordinaux = ["Premier", "Deuxième", "Troisième", "Quatrième", "Cinquième", "Sixième"];

    /// <exception cref="ApercuBulletinImpossibleException">L'élève ne figure pas dans le calcul de sa classe.</exception>
    public static DocumentBulletin Construire(EntreeDocumentBulletin entree)
    {
        var apercu = entree.Apercu;
        var regles = apercu.Modele.Calcul;
        var presentation = apercu.Modele.Presentation;
        var resultat = apercu.Resultat;
        var calcul = resultat.Eleve(entree.EleveId)
            ?? throw new ApercuBulletinImpossibleException("Cet élève n'est plus inscrit dans la classe de ce bulletin : son bulletin ne peut pas être recalculé.");
        var sexe = entree.Eleve?.Sexe;
        var (periode, adjectif) = NaturePeriode(entree.Periode?.Nom);

        return new DocumentBulletin(
            ConstruireEntete(entree),
            Titre(presentation.Titre, adjectif).ToUpper(Francais),
            SousTitre(entree.Periode?.Nom, periode),
            ConstruireIdentite(entree, calcul, resultat.Effectif, sexe),
            ConstruireTableau(entree, calcul, periode, sexe),
            ConstruireBlocs(entree, calcul, regles, presentation),
            new SignaturesDocumentBulletin(
                entree.CommentaireDirection?.Trim() ?? string.Empty,
                Texte(entree.Etablissement.FonctionSignataire) ?? "Le Chef d'établissement",
                Texte(entree.Etablissement.NomSignataire) ?? string.Empty),
            new PiedDocumentBulletin(
                Texte(entree.Etablissement.Ville) is { } ville
                    ? $"Fait à {ville}, le {entree.DateDocument:dd/MM/yyyy}"
                    : $"Fait le {entree.DateDocument:dd/MM/yyyy}",
                $"Version {entree.Version}",
                "Page 1 / 1"));
    }

    private static EnteteDocumentBulletin ConstruireEntete(EntreeDocumentBulletin entree)
    {
        var e = entree.Etablissement;
        var details = new[]
            {
                Texte(e.Ville), Texte(e.Region),
                Texte(e.Telephone) is { } tel ? $"Tél. {tel}" : null,
                Texte(e.Email),
                Texte(e.NumeroAgrement) is { } agrement ? $"Agrément n° {agrement}" : null,
            }
            .Where(t => t is not null)
            .Distinct(StringComparer.OrdinalIgnoreCase);

        return new EnteteDocumentBulletin(
            Texte(e.LogoUrl),
            LignePays,
            string.Join("  ·  ", details),
            e.Nom.Trim().ToUpper(Francais),
            entree.Annee?.Libelle ?? "—");
    }

    private static IdentiteDocumentBulletin ConstruireIdentite(
        EntreeDocumentBulletin entree, ResultatEleveCalcul calcul, int effectif, string? sexe)
    {
        var eleve = entree.Eleve;
        var feminin = string.Equals(sexe?.Trim(), "F", StringComparison.OrdinalIgnoreCase);
        var naissance = eleve?.DateNaissance is { } date
            ? $"{date:dd/MM/yyyy}{(Texte(eleve.LieuNaissance) is { } lieu ? $" à {lieu}" : string.Empty)}"
            : "—";

        return new IdentiteDocumentBulletin(
            eleve is null ? "—" : $"{eleve.Nom.Trim().ToUpper(Francais)} {eleve.Prenom.Trim()}",
            feminin ? "Née le" : "Né le",
            naissance,
            NomProfesseur(entree.ProfesseurPrincipal),
            entree.Classe?.Nom ?? "—",
            Texte(eleve?.NumeroMatricule) ?? "—",
            entree.Apercu.Redoublants.Contains(entree.EleveId) ? "Oui" : "Non",
            calcul.MoyenneGenerale is { } moyenne ? MoteurBulletin.Format(moyenne) : "—",
            RangDocument.Depuis(calcul.Rang, sexe),
            effectif.ToString(CultureInfo.InvariantCulture));
    }

    private static TableauDocumentBulletin ConstruireTableau(
        EntreeDocumentBulletin entree, ResultatEleveCalcul calcul, string periode, string? sexe)
    {
        var apercu = entree.Apercu;
        var presentation = apercu.Modele.Presentation;
        var composantes = apercu.Modele.Calcul.Composantes;
        var multiplie = presentation.NotesMultipliees;
        var resultat = apercu.Resultat;

        // Ordre des disciplines : matières ordinaires par ordre alphabétique, puis EPS, puis conduite (l'ordre choisi par
        // l'école arrive au lot 2 du §114). Une matière sans aucune évaluation dans la période ne s'affiche pas quand le
        // modèle la retire du total : elle n'apporterait qu'une ligne vide.
        var lignes = calcul.Lignes
            .Where(l => !l.NonClasse || l.CompteDansTotal || apercu.MatieresEvaluees.Contains(l.MatiereId))
            .OrderBy(l => l.Nature switch { NatureMatiere.Conduite => 3, NatureMatiere.Eps => 2, NatureMatiere.Facultative => 1, _ => 0 })
            .ThenBy(l => l.Nom, StringComparer.Create(Francais, ignoreCase: true))
            .Select(l =>
            {
                string Valeur(decimal? moyenne) =>
                    moyenne is { } m ? MoteurBulletin.Format(multiplie ? m * l.Coefficient : m) : "—";
                return new LigneDocumentBulletin(
                    l.Nom,
                    ReglesNote.FormaterNombre(l.Coefficient),
                    l.Composantes.Count > 0 ? Valeur(l.Composantes[0].Moyenne) : "—",
                    l.Composantes.Count > 1 ? Valeur(l.Composantes[1].Moyenne) : "—",
                    l.NonClasse ? "NC" : MoteurBulletin.Format(multiplie ? l.Points : l.Moyenne!.Value),
                    RangDocument.Depuis(l.Rang, sexe),
                    MoteurBulletin.SuggererAppreciation(presentation, l.Moyenne) ?? string.Empty);
            })
            .ToList();

        var formule = composantes.Count > 1 && composantes.All(c => c.Poids == composantes[0].Poids)
            ? $"Moyenne de la matière = ({string.Join(" + ", composantes.Select(c => c.Libelle.ToLower(Francais)))}) ÷ {composantes.Count}"
            : "Moyenne de la matière = moyenne pondérée de ses composantes";
        var absente = apercu.Modele.Calcul.ComposanteAbsente == RegleComposanteAbsente.Ignoree
            ? "« — » : composante sans note, non comptée."
            : "« — » : composante sans note, comptée 0.";
        var legende = multiplie
            ? new TexteGras("Notes affichées ", "multipliées par le coefficient", $"  ·  {formule}  ·  {absente}")
            : new TexteGras("Notes sur 20", string.Empty, $"  ·  {formule}  ·  {absente}");

        return new TableauDocumentBulletin(
            composantes.Count > 0 ? composantes[0].Libelle.ToUpper(Francais) : string.Empty,
            composantes.Count > 1 ? composantes[1].Libelle.ToUpper(Francais) : string.Empty,
            multiplie ? "× coeff." : "sur 20",
            lignes,
            ReglesNote.FormaterNombre(calcul.TotalCoefficients),
            MoteurBulletin.Format(calcul.TotalPoints),
            $"Moyenne {(periode == "période" ? "de la" : "du")} {periode}".ToUpper(Francais),
            calcul.MoyenneGenerale is { } mg ? MoteurBulletin.Format(mg) : "—",
            RangDocument.Depuis(calcul.Rang, sexe),
            resultat.Effectif.ToString(CultureInfo.InvariantCulture),
            resultat.MoyenneClasse is { } mc ? MoteurBulletin.Format(mc) : "—",
            resultat.PlusForte is { } pf ? MoteurBulletin.Format(pf) : "—",
            resultat.PlusFaible is { } pb ? MoteurBulletin.Format(pb) : "—",
            apercu.MoyennesAnnuelles.TryGetValue(entree.EleveId, out var annuelle) && annuelle is { } a ? MoteurBulletin.Format(a) : "—",
            NoteAnnuelle(apercu, annuelle, periode),
            legende);
    }

    private static TexteExposant NoteAnnuelle(ApercuBulletinClasse apercu, decimal? annuelle, string periode)
    {
        var pluriel = periode == "période" ? "périodes" : $"{periode}s";
        if (apercu.EstDernierePeriode)
        {
            return annuelle.HasValue
                ? new TexteExposant($"Moyenne des {apercu.NombrePeriodes} {pluriel}")
                : new TexteExposant("Incomplète : une période de l'année n'a pas de moyenne");
        }

        if (apercu.NombrePeriodes == 0)
        {
            return new TexteExposant(string.Empty);
        }

        var n = apercu.NombrePeriodes;
        return new TexteExposant("Calculée à la fin du ", n.ToString(CultureInfo.InvariantCulture), n == 1 ? "er" : "e", $" {periode}");
    }

    private static BlocsDocumentBulletin ConstruireBlocs(
        EntreeDocumentBulletin entree, ResultatEleveCalcul calcul, ReglesCalculBulletin regles, PresentationBulletin presentation)
    {
        // Conduite et travail : saisis par le conseil de classe (lot 4 du §114) — cases vides d'ici là.
        var conduite = presentation.ChoixConduite.Select(c => new CaseACocher(c, false)).ToList();
        var lignesConduite = (conduite.Count + 1) / 2;

        // Tableau d'honneur : la proposition du moteur d'après les seuils du modèle (« Inscrit » = la distinction la plus
        // basse, « Non inscrit » en dessous) ; le conseil de classe pourra la changer (lot 4).
        var distinctions = regles.Distinctions.OrderByDescending(d => d.Seuil).ToList();
        var conduiteNote = calcul.Lignes.FirstOrDefault(l => l.Nature == NatureMatiere.Conduite)?.Moyenne;
        var proposee = MoteurBulletin.ProposerDistinction(regles, calcul.MoyenneGenerale, conduiteNote);
        var distinctionDeBase = distinctions.LastOrDefault();
        var honneurGauche = distinctions.Take(Math.Max(0, distinctions.Count - 1))
            .Select(d => new CaseACocher(d.Libelle, d.Libelle == proposee))
            .ToList();
        var honneurDroite = distinctionDeBase is null
            ? new List<CaseACocher>()
            : [
                new CaseACocher("Inscrit", proposee == distinctionDeBase.Libelle),
                new CaseACocher("Non inscrit", calcul.MoyenneGenerale.HasValue && proposee is null),
            ];

        var assiduite = entree.Apercu.Assiduite.TryGetValue(entree.EleveId, out var a) ? a : AssiduiteEleve.Aucune;
        var decision = Texte(entree.Decision);
        var observations = new[] { regles.LibelleDecisionFavorable, regles.LibelleDecisionDefavorable }
            .Concat(regles.AutresDecisions)
            .Select(d => new CaseACocher(d, decision is not null && string.Equals(d, decision, StringComparison.OrdinalIgnoreCase)))
            .ToList();

        return new BlocsDocumentBulletin(
            conduite.Take(lignesConduite).ToList(),
            conduite.Skip(lignesConduite).ToList(),
            honneurGauche,
            honneurDroite,
            presentation.ChoixTravail.Select(t => new CaseACocher(t, false)).ToList(),
            assiduite.Absences.ToString(CultureInfo.InvariantCulture),
            assiduite.AbsencesJustifiees.ToString(CultureInfo.InvariantCulture),
            assiduite.Retards.ToString(CultureInfo.InvariantCulture),
            observations);
    }

    /// <summary>« semestre » / « semestriel », « trimestre » / « trimestriel », sinon « période ».</summary>
    private static (string Periode, string? Adjectif) NaturePeriode(string? nomPeriode)
    {
        var cle = TexteNormalise.Cle(nomPeriode);
        if (cle.Contains("SEMESTRE", StringComparison.Ordinal)) return ("semestre", "semestriel");
        if (cle.Contains("TRIMESTRE", StringComparison.Ordinal)) return ("trimestre", "trimestriel");
        return ("période", null);
    }

    /// <summary>Le titre du modèle ; « Bulletin semestriel » suit la période réelle (trimestriel pour un trimestre).</summary>
    private static string Titre(string titreModele, string? adjectif)
    {
        var periodique = titreModele.StartsWith("Bulletin semestriel", StringComparison.OrdinalIgnoreCase)
                         || titreModele.StartsWith("Bulletin trimestriel", StringComparison.OrdinalIgnoreCase);
        return periodique ? (adjectif is null ? "Bulletin de notes" : $"Bulletin {adjectif}") : titreModele;
    }

    /// <summary>« Semestre 1 » → « Premier semestre », « Trimestre 2 » → « Deuxième trimestre » ; sinon le nom tel quel.</summary>
    private static string SousTitre(string? nomPeriode, string periode)
    {
        if (string.IsNullOrWhiteSpace(nomPeriode)) return string.Empty;
        var numero = Regex.Match(nomPeriode, @"\d+");
        if (periode != "période" && numero.Success && int.TryParse(numero.Value, out var n) && n >= 1 && n <= Ordinaux.Length)
        {
            return $"{Ordinaux[n - 1]} {periode}";
        }

        return nomPeriode.Trim();
    }

    private static string NomProfesseur(EnseignantApiDto? enseignant)
    {
        if (enseignant is null) return "—";
        var civilite = enseignant.Sexe?.Trim().ToUpperInvariant() switch
        {
            "M" => "M. ",
            "F" => "Mme ",
            _ => string.Empty,
        };
        return $"{civilite}{enseignant.Prenom.Trim()} {enseignant.Nom.Trim()}";
    }

    private static string? Texte(string? valeur) => string.IsNullOrWhiteSpace(valeur) ? null : valeur.Trim();
}
