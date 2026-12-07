using System;
using System.Collections.Generic;
using System.Linq;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.Notes;

/// <summary>Travail 22a : où en est une classe sur la période, dans l'ordre du travail.</summary>
public enum EtapeClasse
{
    Saisie,
    Validation,
    Bulletins,
    Conseil,
    Publies,
}

/// <summary>Travail 22c : état d'un cours (classe × matière). Complet = au moins une évaluation et toutes verrouillées ;
/// EnCours = des évaluations, pas toutes verrouillées ; Vide = aucune évaluation ; NonEnseignee = la matière n'est pas dans la classe.</summary>
public enum EtatCours
{
    Complet,
    EnCours,
    Vide,
    NonEnseignee,
}

public sealed record CelluleAvancement(Guid ClasseId, Guid MatiereId, string Classe, string Matiere, EtatCours Etat, int Evaluations, int Verrouillees)
{
    public string Symbole => Etat switch { EtatCours.Complet => "✓", EtatCours.EnCours => "◐", EtatCours.Vide => "○", _ => "—" };
    public bool EstComplet => Etat == EtatCours.Complet;
    public bool EstEnCours => Etat == EtatCours.EnCours;
    public bool EstVide => Etat == EtatCours.Vide;
    public bool EstCliquable => Etat != EtatCours.NonEnseignee;

    public string Description => Etat switch
    {
        EtatCours.Complet => $"{Classe} · {Matiere} : {Verrouillees} évaluation{(Verrouillees > 1 ? "s" : "")} verrouillée{(Verrouillees > 1 ? "s" : "")}",
        EtatCours.EnCours => $"{Classe} · {Matiere} : {Verrouillees} sur {Evaluations} verrouillée{(Verrouillees > 1 ? "s" : "")}",
        EtatCours.Vide => $"{Classe} · {Matiere} : aucune évaluation",
        _ => $"{Classe} · {Matiere} : matière non enseignée",
    };
}

/// <summary>Une classe dans l'avancement : son étape, ce qui manque en mots, et ses cours dans l'ordre des colonnes de la grille.</summary>
public sealed record AvancementClasse(Guid ClasseId, string Classe, EtapeClasse Etape, string CeQuiManque, IReadOnlyList<CelluleAvancement> Cellules)
{
    public int CoursComplets => Cellules.Count(c => c.Etat == EtatCours.Complet);
    public int CoursEnseignes => Cellules.Count(c => c.Etat != EtatCours.NonEnseignee);
    public bool EstComplete => CoursEnseignes > 0 && CoursComplets == CoursEnseignes;
}

/// <summary>Une étape du pipeline : nombre de classes et part du total (barre).</summary>
public sealed record EtapePipeline(EtapeClasse Etape, string Libelle, int Nombre, double Part)
{
    public string NombreTexte => Nombre.ToString();
}

/// <summary>Calcul PUR de l'avancement d'une période (testable sans base) : rien n'est écrit, tout vient des évaluations, des affectations et des bulletins.</summary>
public static class CalculAvancement
{
    public static readonly IReadOnlyDictionary<EtapeClasse, string> Libelles = new Dictionary<EtapeClasse, string>
    {
        [EtapeClasse.Saisie] = "Saisie",
        [EtapeClasse.Validation] = "Validation",
        [EtapeClasse.Bulletins] = "Bulletins",
        [EtapeClasse.Conseil] = "Conseil",
        [EtapeClasse.Publies] = "Publiés",
    };

    /// <param name="cours">(classe, matière) enseignés : les affectations, déjà restreintes au périmètre de l'utilisateur.</param>
    /// <param name="statutBulletins">Libellé de <see cref="ClasseBulletinLigne"/> par classe (absent = non généré).</param>
    public static IReadOnlyList<AvancementClasse> Calculer(
        IReadOnlyList<(Guid Id, string Nom)> classes, IReadOnlyList<(Guid Id, string Nom)> matieres, IReadOnlySet<(Guid ClasseId, Guid MatiereId)> cours,
        IReadOnlyList<EvaluationApiDto> evaluations, IReadOnlyDictionary<Guid, string> statutBulletins)
    {
        var parCours = evaluations.Where(e => !e.Annulee).GroupBy(e => (e.ClasseId, e.MatiereId))
            .ToDictionary(g => g.Key, g => (Total: g.Count(), Verrouillees: g.Count(e => e.Statut == StatutEvaluationApi.Validee), AValider: g.Count(e => e.Statut == StatutEvaluationApi.Soumise)));

        var resultat = new List<AvancementClasse>();
        foreach (var classe in classes)
        {
            var cellules = matieres.Select(m =>
            {
                if (!cours.Contains((classe.Id, m.Id)))
                {
                    return new CelluleAvancement(classe.Id, m.Id, classe.Nom, m.Nom, EtatCours.NonEnseignee, 0, 0);
                }

                var (total, verrouillees, _) = parCours.GetValueOrDefault((classe.Id, m.Id));
                var etat = total == 0 ? EtatCours.Vide : verrouillees == total ? EtatCours.Complet : EtatCours.EnCours;
                return new CelluleAvancement(classe.Id, m.Id, classe.Nom, m.Nom, etat, total, verrouillees);
            }).ToList();

            var enseignes = cellules.Where(c => c.Etat != EtatCours.NonEnseignee).ToList();
            var aValider = enseignes.Sum(c => parCours.GetValueOrDefault((c.ClasseId, c.MatiereId)).AValider);
            var vides = enseignes.Where(c => c.Etat == EtatCours.Vide).ToList();
            var enCours = enseignes.Where(c => c.Etat == EtatCours.EnCours).ToList();
            var statut = statutBulletins.GetValueOrDefault(classe.Id, ClasseBulletinLigne.LibelleNonGenere);

            EtapeClasse etape;
            string manque;
            if (statut == ClasseBulletinLigne.LibellePublies)
            {
                (etape, manque) = (EtapeClasse.Publies, "Bulletins publiés.");
            }
            else if (statut != ClasseBulletinLigne.LibelleNonGenere)
            {
                (etape, manque) = (EtapeClasse.Conseil, "Bulletins générés : reste le conseil de classe puis la publication.");
            }
            else if (vides.Count > 0 || enCours.Count > aValiderCours(enCours))
            {
                etape = EtapeClasse.Saisie;
                manque = vides.Count > 0
                    ? $"Sans évaluation : {Lister(vides.Select(c => c.Matiere))}."
                    : $"Notes en cours : {Lister(enCours.Select(c => c.Matiere))}.";
            }
            else if (enCours.Count > 0)
            {
                (etape, manque) = (EtapeClasse.Validation, $"{aValider} évaluation{(aValider > 1 ? "s" : "")} à valider.");
            }
            else
            {
                (etape, manque) = (EtapeClasse.Bulletins, enseignes.Count == 0 ? "Aucune matière affectée." : "Tout est verrouillé : les bulletins peuvent être générés.");
            }

            resultat.Add(new AvancementClasse(classe.Id, classe.Nom, etape, manque, cellules));
        }

        return resultat;

        // Un cours « en cours » dont toutes les évaluations non verrouillées sont déjà soumises n'attend plus que la validation.
        int aValiderCours(List<CelluleAvancement> liste) => liste.Count(c =>
        {
            var (total, verrouillees, soumises) = parCours.GetValueOrDefault((c.ClasseId, c.MatiereId));
            return total - verrouillees == soumises;
        });
    }

    public static IReadOnlyList<EtapePipeline> Pipeline(IReadOnlyList<AvancementClasse> classes)
    {
        var total = Math.Max(1, classes.Count);
        return Enum.GetValues<EtapeClasse>()
            .Select(e => { var n = classes.Count(c => c.Etape == e); return new EtapePipeline(e, Libelles[e], n, (double)n / total); })
            .ToList();
    }

    /// <summary>La phrase d'action : la première étape qui retient des classes dit quoi faire.</summary>
    public static string PhraseAction(IReadOnlyList<AvancementClasse> classes)
    {
        if (classes.Count == 0)
        {
            return "Aucune classe sur cette période.";
        }

        int N(EtapeClasse e) => classes.Count(c => c.Etape == e);
        string Cl(int n) => n > 1 ? $"{n} classes" : "1 classe";
        if (N(EtapeClasse.Saisie) is > 0 and var s) return $"{Cl(s)} en saisie : complétez les notes avant de générer les bulletins.";
        if (N(EtapeClasse.Validation) is > 0 and var v) return $"{Cl(v)} attend{(v > 1 ? "ent" : "")} la validation des évaluations.";
        if (N(EtapeClasse.Bulletins) is > 0 and var b) return $"{Cl(b)} prête{(b > 1 ? "s" : "")} : générez les bulletins.";
        if (N(EtapeClasse.Conseil) is > 0 and var c) return $"{Cl(c)} attend{(c > 1 ? "ent" : "")} le conseil de classe et la publication.";
        return "Tous les bulletins de la période sont publiés.";
    }

    private static string Lister(IEnumerable<string> noms)
    {
        var liste = noms.ToList();
        return liste.Count <= 3 ? string.Join(", ", liste) : $"{string.Join(", ", liste.Take(3))} et {liste.Count - 3} autre{(liste.Count - 3 > 1 ? "s" : "")}";
    }
}
