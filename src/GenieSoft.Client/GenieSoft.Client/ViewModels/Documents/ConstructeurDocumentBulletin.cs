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
    DateTime DateDocument,
    VisuelsCarte? Visuels = null);

/// <summary>Met en forme la page A4 d'un élève (RAPPORT.md §116), au modèle « Collège / lycée » de la maquette validée :
/// fonction pure, tous les nombres viennent du moteur du Domaine (<see cref="MoteurBulletin"/>), arrondis seulement ici.</summary>
public static class ConstructeurDocumentBulletin
{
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
        var conseil = ConseilDe(entree);

        return new DocumentBulletin(
            ConstruireEntete(entree),
            Titre(presentation.Titre, adjectif).ToUpper(Francais),
            presentation.Disposition == DispositionBulletin.Professionnelle
                ? $"{Texte(entree.Periode?.Nom) ?? periode} · Année scolaire {entree.Annee?.Libelle ?? "—"}"
                : SousTitre(entree.Periode?.Nom, periode),
            ConstruireIdentite(entree, calcul, resultat.Effectif, sexe),
            ConstruireTableau(entree, calcul, periode, sexe),
            ConstruireBlocs(entree, calcul, regles, presentation, conseil),
            new SignaturesDocumentBulletin(
                Texte(conseil?.AppreciationGenerale) ?? entree.CommentaireDirection?.Trim() ?? string.Empty,
                Texte(entree.Etablissement.FonctionSignataire) ?? "Le Chef d'établissement",
                Texte(entree.Etablissement.NomSignataire) ?? string.Empty,
                entree.Etablissement.SignatureNumeriqueCarte ? entree.Visuels?.Signature : null,
                entree.Etablissement.SignatureNumeriqueCarte ? entree.Visuels?.Cachet : null),
            new PiedDocumentBulletin(
                Texte(entree.Etablissement.Ville) is { } ville
                    ? $"Fait à {ville}, le {entree.DateDocument:dd/MM/yyyy}"
                    : $"Fait le {entree.DateDocument:dd/MM/yyyy}",
                $"Version {entree.Version}",
                "Page 1 / 1"),
            presentation.Disposition);
    }

    /// <summary>L'en-tête est le même sur tous les documents officiels (bulletin, reçu, certificat : RAPPORT.md §124).</summary>
    private static EnteteDocumentBulletin ConstruireEntete(EntreeDocumentBulletin entree) =>
        EnteteEtablissementDocument.Construire(
            entree.Etablissement,
            entree.Annee?.Libelle ?? "—",
            entree.Apercu.Modele.Presentation.LignesEntete.Where(l => !string.IsNullOrWhiteSpace(l)).Select(l => l.Trim()).ToList());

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
            effectif.ToString(CultureInfo.InvariantCulture),
            eleve is null ? "—" : eleve.Nom.Trim().ToUpper(Francais),
            eleve is null ? "—" : eleve.Prenom.Trim(),
            Texte(entree.Periode?.Nom) ?? "—");
    }

    private static TableauDocumentBulletin ConstruireTableau(
        EntreeDocumentBulletin entree, ResultatEleveCalcul calcul, string periode, string? sexe)
    {
        var apercu = entree.Apercu;
        var presentation = apercu.Modele.Presentation;
        var composantes = apercu.Modele.Calcul.Composantes;
        var multiplie = presentation.NotesMultipliees;
        var resultat = apercu.Resultat;

        // Ordre des disciplines : celui choisi par l'école (Paramètres › Matières, « Place sur le bulletin »), puis la nature (les
        // matières ordinaires avant l'EPS, puis la conduite, pour une matière sans place choisie), puis l'ordre alphabétique. Une
        // matière sans aucune évaluation dans la période ne s'affiche pas quand le modèle la retire du total : elle n'apporterait
        // qu'une ligne vide.
        var professionnelle = presentation.Disposition == DispositionBulletin.Professionnelle;
        var lignes = calcul.Lignes
            .Where(l => !l.NonClasse || l.CompteDansTotal || apercu.MatieresEvaluees.Contains(l.MatiereId))
            .OrderBy(l => l.Ordre)
            .ThenBy(l => l.Nature switch { NatureMatiere.Conduite => 3, NatureMatiere.Eps => 2, NatureMatiere.Facultative => 1, _ => 0 })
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
                    AppreciationDe(apercu, entree.EleveId, l.MatiereId) ?? MoteurBulletin.SuggererAppreciation(presentation, l.Moyenne) ?? string.Empty,
                    MoteurBulletin.Format(l.Points));
            })
            .ToList();

        // Conduite automatique (note de conduite par défaut de l'école) : hors des matières, ligne grisée au-dessus du TOTAL.
        LigneDocumentBulletin? conduite = null;
        if (calcul.Conduite is { Moyenne: { } noteConduite } ligneConduite)
        {
            var fixee = ConseilDe(entree)?.NoteConduite is not null;
            conduite = new LigneDocumentBulletin(
                "CONDUITE",
                ReglesNote.FormaterNombre(ligneConduite.Coefficient),
                LigneDocumentBulletin.Vide,
                LigneDocumentBulletin.Vide,
                MoteurBulletin.Format(multiplie ? ligneConduite.Points : noteConduite),
                RangDocument.Aucun,
                fixee ? "fixée au conseil de classe" : "note par défaut de l'école",
                MoteurBulletin.Format(ligneConduite.Points));
        }

        var formule = composantes.Count > 1 && composantes.All(c => c.Poids == composantes[0].Poids)
            ? $"Moyenne de la matière = ({string.Join(" + ", composantes.Select(c => c.Libelle.ToLower(Francais)))}) ÷ {composantes.Count}"
            : "Moyenne de la matière = moyenne pondérée de ses composantes";
        var absente = apercu.Modele.Calcul.ComposanteAbsente == RegleComposanteAbsente.Ignoree
            ? "« — » : composante sans note, non comptée."
            : "« — » : composante sans note, comptée 0.";
        var legende = multiplie
            ? new TexteGras("Notes affichées ", "multipliées par le coefficient", $"  ·  {formule}  ·  {absente}")
            : new TexteGras("Notes sur 20", string.Empty, $"  ·  {formule}  ·  {absente}");
        var annuelleConnue = apercu.MoyennesAnnuelles.TryGetValue(entree.EleveId, out var moyenneAnnuelle) && moyenneAnnuelle.HasValue;

        string libellePeriode = $"Moyenne {(periode == "période" ? "de la" : "du")} {periode}".ToUpper(Francais);
        var libelleAnnuelle = "MOYENNE ANNUELLE";
        var formulePeriode = string.Empty;
        var formuleAnnuelle = string.Empty;
        if (professionnelle)
        {
            // Mise en page « Formation professionnelle » : « MOYENNE SEMESTRIELLE (MS2) » et « MOYENNE ANNUELLE (MA) », chacune avec
            // son calcul écrit en toutes lettres (« 115,50 ÷ 26 », « (MS1 + MS2) ÷ 2 = (9,14 + 4,44) ÷ 2 »).
            var sigle = periode switch { "semestre" => "MS", "trimestre" => "MT", _ => "MP" };
            var adjectif = periode switch { "semestre" => "SEMESTRIELLE", "trimestre" => "TRIMESTRIELLE", _ => "DE LA PÉRIODE" };
            libellePeriode = apercu.NumeroPeriode > 0
                ? $"MOYENNE {adjectif} ({sigle}{apercu.NumeroPeriode.ToString(CultureInfo.InvariantCulture)})"
                : $"MOYENNE {adjectif}";
            libelleAnnuelle = "MOYENNE ANNUELLE (MA)";
            formulePeriode = calcul.MoyenneGenerale.HasValue
                ? $"{MoteurBulletin.Format(calcul.TotalPoints)} ÷ {ReglesNote.FormaterNombre(calcul.TotalCoefficients)}"
                : string.Empty;
            formuleAnnuelle = FormuleAnnuelle(entree, apercu, sigle, periode, annuelleConnue);
            legende = apercu.Modele.Calcul.MatiereSansNote == RegleMatiereSansNote.CompteZero
                ? new TexteGras("Points = moyenne × coefficient  ·  ", "NC", " : aucune note (non classé), compte 0 point, coefficient maintenu  ·  0,00 : note réellement obtenue.")
                : new TexteGras("Points = moyenne × coefficient  ·  ", "NC", " : aucune note (non classé), coefficient retiré du total.");
        }

        return new TableauDocumentBulletin(
            composantes.Count > 0 ? composantes[0].Libelle.ToUpper(Francais) : string.Empty,
            composantes.Count > 1 ? composantes[1].Libelle.ToUpper(Francais) : string.Empty,
            multiplie ? "× coeff." : "sur 20",
            lignes,
            ReglesNote.FormaterNombre(calcul.TotalCoefficients),
            MoteurBulletin.Format(calcul.TotalPoints),
            libellePeriode,
            calcul.MoyenneGenerale is { } mg ? MoteurBulletin.Format(mg) : "—",
            RangDocument.Depuis(calcul.Rang, sexe),
            resultat.Effectif.ToString(CultureInfo.InvariantCulture),
            resultat.MoyenneClasse is { } mc ? MoteurBulletin.Format(mc) : "—",
            resultat.PlusForte is { } pf ? MoteurBulletin.Format(pf) : "—",
            resultat.PlusFaible is { } pb ? MoteurBulletin.Format(pb) : "—",
            annuelleConnue ? MoteurBulletin.Format(moyenneAnnuelle!.Value) : "—",
            NoteAnnuelle(apercu, moyenneAnnuelle, periode),
            legende,
            libelleAnnuelle,
            formulePeriode,
            formuleAnnuelle,
            conduite);
    }

    /// <summary>Le calcul de la moyenne annuelle, écrit comme sur le papier : « (MS1 + MS2) ÷ 2 = (9,14 + 4,44) ÷ 2 ». Avant la dernière
    /// période, ou si une moyenne de période manque, le texte dit pourquoi elle n'est pas là.</summary>
    private static string FormuleAnnuelle(EntreeDocumentBulletin entree, ApercuBulletinClasse apercu, string sigle, string periode, bool connue)
    {
        var regles = apercu.Modele.Calcul;
        if (regles.MoyenneAnnuelle == ModeMoyenneAnnuelle.Aucune)
        {
            return string.Empty;
        }

        if (!apercu.EstDernierePeriode)
        {
            return apercu.NombrePeriodes == 0 ? string.Empty : $"Calculée à la fin du {apercu.NombrePeriodes.ToString(CultureInfo.InvariantCulture)}{(apercu.NombrePeriodes == 1 ? "er" : "e")} {periode}";
        }

        if (!connue || apercu.MoyennesPeriodes is null || !apercu.MoyennesPeriodes.TryGetValue(entree.EleveId, out var parPeriode))
        {
            return "Incomplète : une période de l'année n'a pas de moyenne";
        }

        var noms = Enumerable.Range(1, parPeriode.Count).Select(i => $"{sigle}{i}").ToList();
        var valeurs = parPeriode.Select(m => m.HasValue ? MoteurBulletin.Format(m.Value) : "—").ToList();
        switch (regles.MoyenneAnnuelle)
        {
            case ModeMoyenneAnnuelle.MoyennePeriodes:
                return $"({string.Join(" + ", noms)}) ÷ {parPeriode.Count} = ({string.Join(" + ", valeurs)}) ÷ {parPeriode.Count}";
            case ModeMoyenneAnnuelle.Ponderee:
                var poids = Enumerable.Range(0, parPeriode.Count).Select(i => i < regles.PoidsPeriodes.Count ? regles.PoidsPeriodes[i] : 1m).ToList();
                var total = ReglesNote.FormaterNombre(poids.Sum());
                return $"({string.Join(" + ", noms.Select((n, i) => $"{n} × {ReglesNote.FormaterNombre(poids[i])}"))}) ÷ {total}"
                       + $" = ({string.Join(" + ", valeurs.Select((v, i) => $"{v} × {ReglesNote.FormaterNombre(poids[i])}"))}) ÷ {total}";
            default:
                return "Calculée sur toutes les notes de l'année";
        }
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

    /// <summary>Ce que le conseil de classe a décidé pour cet élève ; null tant que le conseil ne l'a pas enregistré (RAPPORT.md §121).</summary>
    private static DecisionConseilApiDto? ConseilDe(EntreeDocumentBulletin entree) =>
        entree.Apercu.Conseil is { } parEleve && parEleve.TryGetValue(entree.EleveId, out var decision) ? decision : null;

    /// <summary>L'appréciation écrite par l'enseignant pour cet élève dans cette matière, ou null (la suggestion du modèle prend alors sa place).</summary>
    private static string? AppreciationDe(ApercuBulletinClasse apercu, Guid eleveId, Guid matiereId) =>
        apercu.Appreciations is { } textes && textes.TryGetValue((eleveId, matiereId), out var texte) ? Texte(texte) : null;

    private static bool MemeChoix(string? a, string? b) =>
        string.Equals(TexteNormalise.Cle(a), TexteNormalise.Cle(b), StringComparison.Ordinal);

    private static BlocsDocumentBulletin ConstruireBlocs(
        EntreeDocumentBulletin entree, ResultatEleveCalcul calcul, ReglesCalculBulletin regles, PresentationBulletin presentation,
        DecisionConseilApiDto? conseil)
    {
        // Conduite et travail : choisis par le conseil de classe (RAPPORT.md §121) — cases vides tant qu'il n'est pas enregistré.
        var conduite = presentation.ChoixConduite
            .Select(c => new CaseACocher(c, conseil is not null && Texte(conseil.Conduite) is not null && MemeChoix(c, conseil.Conduite)))
            .ToList();
        var lignesConduite = (conduite.Count + 1) / 2;

        // Tableau d'honneur : la distinction retenue par le conseil si elle a été enregistrée, sinon la proposition du moteur d'après les
        // seuils du modèle (« Inscrit » = la distinction la plus basse, « Non inscrit » en dessous).
        var distinctions = regles.Distinctions.OrderByDescending(d => d.Seuil).ToList();
        var conduiteNote = (calcul.Conduite ?? calcul.Lignes.FirstOrDefault(l => l.Nature == NatureMatiere.Conduite))?.Moyenne;
        var proposee = conseil is not null
            ? distinctions.FirstOrDefault(d => MemeChoix(d.Libelle, conseil.Distinction))?.Libelle
            : MoteurBulletin.ProposerDistinction(regles, calcul.MoyenneGenerale, conduiteNote);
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
        var decision = Texte(conseil?.Decision) ?? Texte(entree.Decision);
        var observations = new[] { regles.LibelleDecisionFavorable, regles.LibelleDecisionDefavorable }
            .Concat(regles.AutresDecisions)
            .Select(d => new CaseACocher(d, decision is not null && string.Equals(d, decision, StringComparison.OrdinalIgnoreCase)))
            .ToList();

        return new BlocsDocumentBulletin(
            conduite.Take(lignesConduite).ToList(),
            conduite.Skip(lignesConduite).ToList(),
            honneurGauche,
            honneurDroite,
            presentation.ChoixTravail
                .Select(t => new CaseACocher(t, conseil is not null && Texte(conseil.Travail) is not null && MemeChoix(t, conseil.Travail)))
                .ToList(),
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
