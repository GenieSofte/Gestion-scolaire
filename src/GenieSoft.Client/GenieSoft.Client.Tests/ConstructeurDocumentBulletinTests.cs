using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Documents;
using GenieSoft.Client.Views.Documents;
using GenieSoft.Domain.Bulletins;
using GenieSoft.Domain.Enums;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// La page A4 du bulletin (RAPPORT.md §116), au modèle de la maquette validée maquette-college-lycee.png : le bulletin
/// réel n° 1 (CES Ibil, total 296,625, moyenne 10,99) doit s'y lire comme sur la maquette — colonnes « notes de classe »,
/// « composition » et « moyenne » multipliées par le coefficient, totaux, rang, cases et pied de page.
/// </summary>
public class ConstructeurDocumentBulletinTests
{
    /// <summary>La classe du bulletin 1 : l'élève et quelques camarades plus forts ou plus faibles (pour les rangs et
    /// les statistiques de la classe).</summary>
    internal static (ApercuBulletinClasse Apercu, Guid EleveId) Bulletin1(
        int numeroPeriode = 1, int nombrePeriodes = 2, decimal? moyenneAnnuelle = null, bool redoublant = false,
        decimal? conduiteParDefaut = null, decimal? coefficientConduite = null)
    {
        var eleves = new List<EleveCalcul>();
        var matieres = new List<MatiereCalcul>();
        var evaluations = new List<EvaluationCalcul>();
        var notes = new List<NoteCalcul>();
        var eleve = Guid.NewGuid();
        eleves.Add(new EleveCalcul(eleve, true, "M"));

        Guid Matiere(string nom, decimal coef, NatureMatiere nature = NatureMatiere.Normale)
        {
            var id = Guid.NewGuid();
            matieres.Add(new MatiereCalcul(id, nom, nature, coef));
            return id;
        }

        Guid Evaluation(Guid matiere, CategorieEvaluation categorie)
        {
            var id = Guid.NewGuid();
            evaluations.Add(new EvaluationCalcul(id, matiere, categorie.ToString(), categorie, 20m, 1m));
            return id;
        }

        void Notes(string nom, decimal coef, decimal classe, decimal? composition, NatureMatiere nature = NatureMatiere.Normale)
        {
            var m = Matiere(nom, coef, nature);
            notes.Add(new NoteCalcul(eleve, Evaluation(m, nature == NatureMatiere.Conduite ? CategorieEvaluation.Autre : CategorieEvaluation.Devoir), classe, false));
            if (composition is { } c)
            {
                notes.Add(new NoteCalcul(eleve, Evaluation(m, CategorieEvaluation.Composition), c, false));
            }
        }

        Notes("Français", 3, 9, 13);
        Notes("Philosophie", 2, 9, 12);
        Notes("Histoire", 1, 7, 7);
        Notes("Géographie", 1, 8, 8);
        Notes("Anglais", 2, 13, 11.75m);
        Notes("Mathématiques", 5, 8, 6.75m);
        Notes("Sciences physiques", 5, 11, 15);
        Notes("Sciences de la vie et de la Terre", 5, 12, 12);
        Notes("EF", 1, 14, 12);
        Notes("Éducation physique et sportive", 1, 10, null, NatureMatiere.Eps);
        Notes("Conduite", 1, 18, null, NatureMatiere.Conduite);

        // Camarades notés en français seulement : 15,32 / 12,00 / 12,00 au-dessus, 9,50 / 4,10 en dessous.
        var francais = matieres.Single(m => m.Nom == "Français").Id;
        var devoirFrancais = evaluations.First(e => e.MatiereId == francais).Id;
        foreach (var moyenne in new[] { 15.32m, 12m, 12m, 9.5m, 4.1m })
        {
            var camarade = Guid.NewGuid();
            eleves.Add(new EleveCalcul(camarade, true));
            notes.Add(new NoteCalcul(camarade, devoirFrancais, moyenne, false));
        }

        var modele = ModelesBulletinPrets.CollegeLycee;
        var resultat = MoteurBulletin.Calculer(new EntreeCalculBulletin(
            modele.Calcul, eleves, matieres, evaluations, notes, conduiteParDefaut, null, coefficientConduite));
        var annuelles = moyenneAnnuelle is { } a ? new Dictionary<Guid, decimal?> { [eleve] = a } : new Dictionary<Guid, decimal?>();
        return (new ApercuBulletinClasse(
            modele, resultat, numeroPeriode, nombrePeriodes, annuelles,
            new Dictionary<Guid, AssiduiteEleve> { [eleve] = new(4, 2, 1) },
            redoublant ? new HashSet<Guid> { eleve } : new HashSet<Guid>(),
            matieres.Select(m => m.Id).ToHashSet()), eleve);
    }

    /// <summary>Calcul d'une classe simple : une évaluation « devoir » par matière, des notes par élève.</summary>
    internal static ApercuBulletinClasse Apercu(
        IReadOnlyList<EleveCalcul> eleves, IReadOnlyList<(string Nom, decimal? Coefficient)> matieres,
        IReadOnlyList<(Guid EleveId, string Matiere, decimal Note)> notes)
    {
        var ids = matieres.ToDictionary(m => m.Nom, _ => Guid.NewGuid());
        var evaluations = matieres.ToDictionary(m => m.Nom, m => new EvaluationCalcul(Guid.NewGuid(), ids[m.Nom], "Devoir", CategorieEvaluation.Devoir, 20m, 1m));
        var modele = ModelesBulletinPrets.CollegeLycee;
        var resultat = MoteurBulletin.Calculer(new EntreeCalculBulletin(
            modele.Calcul,
            eleves,
            matieres.Select(m => new MatiereCalcul(ids[m.Nom], m.Nom, ClassementProvisoire.Nature(m.Nom), m.Coefficient)).ToList(),
            evaluations.Values.ToList(),
            notes.Select(n => new NoteCalcul(n.EleveId, evaluations[n.Matiere].Id, n.Note, false)).ToList()));
        return new ApercuBulletinClasse(
            modele, resultat, 1, 2, new Dictionary<Guid, decimal?>(), new Dictionary<Guid, AssiduiteEleve>(),
            new HashSet<Guid>(), ids.Values.ToHashSet());
    }

    internal static EntreeDocumentBulletin Entree(ApercuBulletinClasse apercu, Guid eleveId, string? decision = null, string sexe = "M") => new(
        apercu,
        eleveId,
        new EleveApiDto(eleveId, "2019-0412", "Ibrahim", "Souley", Guid.NewGuid(), true, sexe, new DateTime(2005, 3, 12), "Mirriah"),
        new ClasseApiDto(Guid.NewGuid(), "Terminale D", Guid.NewGuid(), null, Guid.NewGuid(), 70, CycleApi.Lycee, TypeEnseignementApi.General, null),
        new PeriodeNotationApiDto(Guid.NewGuid(), Guid.NewGuid(), "Semestre 1", new DateTime(2025, 10, 1), new DateTime(2026, 2, 10), false, true),
        new AnneeScolaireApiDto(Guid.NewGuid(), "2025-2026", new DateTime(2025, 10, 1), new DateTime(2026, 7, 31)),
        new EtablissementApiDto(Guid.NewGuid(), "CES Ibil", SecteurApi.Public, "Mirriah", "Zinder", "+227 20 00 00 00", null, null,
            "Moussa Hamidou", "Le Proviseur", null, 10m, 7, 70, false, false,
            IntituleEtat: "République du Niger", DeviseNationale: "Fraternité – Travail – Progrès",
            MinistereGeneral: "Ministère de l'Éducation Nationale",
            MinistereProfessionnel: "Ministère de l'Enseignement Professionnel et Technique", DirectionRegionale: "D.R.E.S / Zinder"),
        new EnseignantApiDto(Guid.NewGuid(), "Issa", "Garba", Guid.NewGuid(), true, null, "M", null, null, null),
        "Résultats passables. Doit fournir plus d'efforts en mathématiques et en histoire-géographie.",
        decision,
        new DateTime(2026, 2, 15));

    [Fact]
    public void Le_bulletin_1_se_lit_comme_sur_la_maquette()
    {
        var (apercu, eleve) = Bulletin1();

        var document = ConstructeurDocumentBulletin.Construire(Entree(apercu, eleve));

        Assert.Equal("RÉPUBLIQUE DU NIGER", document.Entete.LignePays);
        Assert.Equal("CES IBIL", document.Entete.NomEcole);
        Assert.Equal("Mirriah  ·  Zinder  ·  Tél. +227 20 00 00 00", document.Entete.LigneDetails);
        // Une information par ligne (RAPPORT.md §238) : le ministère, la direction régionale, puis le lieu et le téléphone.
        Assert.Equal(("Ministère de l'Éducation Nationale", "D.R.E.S / Zinder"), (document.Entete.LigneMinistere, document.Entete.LigneDirection));
        Assert.Equal(["Mirriah, Zinder", "Tél. +227 20 00 00 00"], document.Entete.Coordonnees);
        Assert.Equal("2025-2026", document.Entete.AnneeScolaire);
        Assert.Equal("BULLETIN SEMESTRIEL", document.Titre);
        Assert.Equal("Premier semestre", document.SousTitre);

        Assert.Equal("SOULEY Ibrahim", document.Identite.NomPrenom);
        Assert.Equal("Né le", document.Identite.LibelleNaissance);
        Assert.Equal("12/03/2005 à Mirriah", document.Identite.Naissance);
        Assert.Equal("M. Issa Garba", document.Identite.ProfesseurPrincipal);
        Assert.Equal("Non", document.Identite.Redoublant);
        Assert.Equal("10,99", document.Identite.Moyenne);

        var tableau = document.Tableau;
        Assert.Equal("NOTES DE CLASSE", tableau.LibelleComposante1);
        Assert.Equal("COMPOSITION", tableau.LibelleComposante2);
        Assert.Equal("× coeff.", tableau.SousTitreNotes);
        var francais = tableau.Lignes.Single(l => l.Discipline == "Français");
        Assert.Equal(("3", "27,00", "39,00", "33,00", "Passable"),
            (francais.Coefficient, francais.Composante1, francais.Composante2, francais.Moyenne, francais.Appreciation));
        // Échelle de la maquette : 7 → « Très insuffisant », 8 → « Faible », 12,375 → « Assez bien ».
        Assert.Equal("Très insuffisant", tableau.Lignes.Single(l => l.Discipline == "Histoire").Appreciation);
        Assert.Equal("Faible", tableau.Lignes.Single(l => l.Discipline == "Géographie").Appreciation);
        Assert.Equal("Assez bien", tableau.Lignes.Single(l => l.Discipline == "Anglais").Appreciation);
        var maths = tableau.Lignes.Single(l => l.Discipline == "Mathématiques");
        Assert.Equal(("40,00", "33,75", "36,88"), (maths.Composante1, maths.Composante2, maths.Moyenne));
        var eps = tableau.Lignes.Single(l => l.Discipline == "Éducation physique et sportive");
        Assert.Equal(("10,00", "—", "10,00"), (eps.Composante1, eps.Composante2, eps.Moyenne));
        Assert.True(eps.Composante2Vide);
        var conduite = tableau.Lignes.Last();
        Assert.Equal(("Conduite", "—", "—", "18,00"), (conduite.Discipline, conduite.Composante1, conduite.Composante2, conduite.Moyenne));
        Assert.True(conduite.Rang.EstAucun);
        Assert.Equal("Éducation physique et sportive", tableau.Lignes[^2].Discipline);

        Assert.Equal("27", tableau.TotalCoefficients);
        Assert.Equal("296,63", tableau.TotalPoints);
        Assert.Equal("MOYENNE DU SEMESTRE", tableau.LibelleMoyennePeriode);
        Assert.Equal("10,99", tableau.MoyennePeriode);
        Assert.Equal(("4", "e"), (tableau.Rang.Nombre, tableau.Rang.Suffixe));
        Assert.Null(tableau.Conduite);
        Assert.Equal("6", tableau.Effectif);
        Assert.Equal(" élèves classés", tableau.SuiteEffectif);
        Assert.Equal("15,32", tableau.PlusForte);
        Assert.Equal("4,10", tableau.PlusFaible);
        Assert.Equal("—", tableau.MoyenneAnnuelle);
        Assert.Equal(new TexteExposant("Calculée à la fin du ", "2", "e", " semestre"), tableau.NoteAnnuelle);

        var blocs = document.Blocs;
        Assert.Equal(["Bien", "Passable", "Mal"], blocs.ConduiteGauche.Select(c => c.Libelle));
        Assert.Equal(["Avertissement", "Blâme"], blocs.ConduiteDroite.Select(c => c.Libelle));
        Assert.Equal(["Félicitations", "Encouragements"], blocs.HonneurGauche.Select(c => c.Libelle));
        Assert.Equal(["Inscrit", "Non inscrit"], blocs.HonneurDroite.Select(c => c.Libelle));
        Assert.True(blocs.HonneurDroite.Single(c => c.Libelle == "Non inscrit").Cochee); // 10,99 < 12
        Assert.Equal(("4", "2", "1"), (blocs.Absences, blocs.AbsencesJustifiees, blocs.Retards));
        Assert.Equal(["Passe", "Redouble", "Exclu"], blocs.Observations.Select(c => c.Libelle));
        Assert.DoesNotContain(blocs.Observations, c => c.Cochee);

        Assert.Equal("Le Proviseur", document.Signatures.Fonction);
        Assert.Equal("Moussa Hamidou", document.Signatures.Nom);
        Assert.StartsWith("Résultats passables.", document.Signatures.AppreciationChef);
        Assert.Equal("Fait à Mirriah, le 15/02/2026", document.Pied.FaitA);
        // Ni version ni numéro de page au pied du bulletin (RAPPORT.md §238).
        Assert.Equal((string.Empty, string.Empty), (document.Pied.Version, document.Pied.Page));
    }

    [Fact]
    public void Rangs_ex_aequo_redoublant_feminin_et_decision_cochee()
    {
        var (apercu, eleve) = Bulletin1(redoublant: true);

        var document = ConstructeurDocumentBulletin.Construire(Entree(apercu, eleve, decision: "redouble", sexe: "F"));

        Assert.Equal("Oui", document.Identite.Redoublant);
        Assert.Equal("Née le", document.Identite.LibelleNaissance);
        Assert.True(document.Blocs.Observations.Single(c => c.Libelle == "Redouble").Cochee);
        // Français : 15,32 puis 12 / 12 (ex aequo, 2e), l'élève (11,00) est 4e.
        var francais = document.Tableau.Lignes.Single(l => l.Discipline == "Français");
        Assert.Equal(("4", "e", false), (francais.Rang.Nombre, francais.Rang.Suffixe, francais.Rang.ExAequo));
        Assert.Equal(("1", "re"), (document.Tableau.Lignes.Single(l => l.Discipline == "Anglais").Rang.Nombre,
            document.Tableau.Lignes.Single(l => l.Discipline == "Anglais").Rang.Suffixe));
    }

    [Fact]
    public void A_la_derniere_periode_la_moyenne_annuelle_est_affichee()
    {
        var (apercu, eleve) = Bulletin1(numeroPeriode: 2, nombrePeriodes: 2, moyenneAnnuelle: 11.5m);

        var tableau = ConstructeurDocumentBulletin.Construire(Entree(apercu, eleve)).Tableau;

        Assert.Equal("11,50", tableau.MoyenneAnnuelle);
        Assert.True(tableau.MoyenneAnnuelleConnue);
        Assert.Equal("Moyenne des 2 semestres", tableau.NoteAnnuelle.Avant);
    }

    /// <summary>Note de conduite par défaut (16, coefficient 2) : la conduite quitte les matières pour une ligne grisée au-dessus du
    /// TOTAL, comptée dans le total (27 − 1 + 2 coefficients ; 296,625 − 18 + 32 points), sans texte qui explique le calcul
    /// (RAPPORT.md §238).</summary>
    [Fact]
    public void La_conduite_automatique_est_une_ligne_a_part_au_dessus_du_total()
    {
        var (apercu, eleve) = Bulletin1(conduiteParDefaut: 16m, coefficientConduite: 2m);

        var tableau = ConstructeurDocumentBulletin.Construire(Entree(apercu, eleve)).Tableau;

        Assert.DoesNotContain(tableau.Lignes, l => l.Discipline == "Conduite");
        Assert.NotNull(tableau.Conduite);
        Assert.Equal(("CONDUITE", "2", "32,00", "32,00", string.Empty),
            (tableau.Conduite.Discipline, tableau.Conduite.Coefficient, tableau.Conduite.Moyenne, tableau.Conduite.Points, tableau.Conduite.Appreciation));
        Assert.True(tableau.AUneConduite);
        Assert.Equal("28", tableau.TotalCoefficients);
        Assert.Equal("310,63", tableau.TotalPoints);
    }

    /// <summary>Le quadrillage reste aligné : chaque colonne commence à la même abscisse sur l'en-tête, chaque ligne et
    /// les totaux (RAPPORT.md §114.8, « test automatique d'alignement »), et la page garde la taille d'une feuille A4.</summary>
    [AvaloniaFact]
    public void La_page_A4_garde_ses_colonnes_alignees_sur_toutes_les_lignes()
    {
        var (apercu, eleve) = Bulletin1(conduiteParDefaut: 18m);
        var page = new DocumentBulletinView { DataContext = ConstructeurDocumentBulletin.Construire(Entree(apercu, eleve)) };
        var fenetre = new Window { Width = 900, Height = 1300, Content = page };
        fenetre.Show();

        var grilles = page.GetVisualDescendants().OfType<Grid>()
            .Where(g => g.ColumnDefinitions.Count == 8)
            .ToList();
        Assert.True(grilles.Count >= 11 + 1 + 4, $"Grilles du tableau trouvées : {grilles.Count}.");

        double Abscisse(Grid grille, int colonne)
        {
            var cellule = grille.Children.OfType<Control>().First(c => Grid.GetColumn(c) == colonne);
            return cellule.TranslatePoint(new Point(0, 0), page)!.Value.X;
        }

        foreach (var colonne in new[] { 1, 4, 5 })
        {
            var abscisses = grilles.Select(g => Math.Round(Abscisse(g, colonne), 1)).Distinct().ToList();
            Assert.True(abscisses.Count == 1, $"Colonne {colonne} décalée : {string.Join(" ; ", abscisses)}.");
        }

        Assert.Equal(794, page.Bounds.Width);
        Assert.True(page.Bounds.Height >= 1123, $"Hauteur de la page : {page.Bounds.Height}.");
        fenetre.Close();
    }
}

/// <summary>Service d'aperçu figé pour les tests de l'écran : rend le calcul fourni, sans lire aucune base.</summary>
internal sealed class ApercuFixe(Func<ApercuBulletinClasse> calcul) : IServiceApercuBulletin
{
    public Task<ApercuBulletinClasse> CalculerAsync(Guid classeId, Guid periodeId, CancellationToken ct, Guid? matiereId = null, bool inclureNonValidees = false) => Task.FromResult(calcul());
}
