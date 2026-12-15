using GenieSoft.Domain.Bulletins;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Regles;

namespace GenieSoft.Domain.Tests.Bulletins;

/// <summary>Tests de référence du moteur unique (RAPPORT.md §114.8) : les deux bulletins réels au centime près, puis
/// chaque règle du modèle.</summary>
public class MoteurBulletinTests
{
    /// <summary>Petite classe de test : matières, évaluations et notes ajoutées en une ligne.</summary>
    private sealed class Classe
    {
        public List<EleveCalcul> Eleves { get; } = [];
        public List<MatiereCalcul> Matieres { get; } = [];
        public List<EvaluationCalcul> Evaluations { get; } = [];
        public List<NoteCalcul> Notes { get; } = [];

        public Guid Eleve(bool classable = true)
        {
            var id = Guid.NewGuid();
            Eleves.Add(new EleveCalcul(id, classable));
            return id;
        }

        public Guid Matiere(string nom, decimal? coefficient, NatureMatiere nature = NatureMatiere.Normale)
        {
            var id = Guid.NewGuid();
            Matieres.Add(new MatiereCalcul(id, nom, nature, coefficient));
            return id;
        }

        public Guid Evaluation(Guid matiereId, CategorieEvaluation categorie, decimal bareme = 20m, decimal coefficient = 1m, string libelle = "Éval")
        {
            var id = Guid.NewGuid();
            Evaluations.Add(new EvaluationCalcul(id, matiereId, libelle, categorie, bareme, coefficient));
            return id;
        }

        public void Note(Guid eleveId, Guid evaluationId, decimal? valeur, bool absent = false) =>
            Notes.Add(new NoteCalcul(eleveId, evaluationId, valeur, absent));

        /// <summary>Une évaluation par note : la note de l'élève dans la matière et la catégorie données.</summary>
        public void NoteSimple(Guid eleveId, Guid matiereId, CategorieEvaluation categorie, decimal valeur) =>
            Note(eleveId, Evaluation(matiereId, categorie), valeur);

        public ResultatCalculBulletin Calculer(DefinitionModeleBulletin modele) =>
            MoteurBulletin.Calculer(new EntreeCalculBulletin(modele.Calcul, Eleves, Matieres, Evaluations, Notes));

        public ResultatCalculBulletin Calculer(
            DefinitionModeleBulletin modele, decimal? conduiteParDefaut, IReadOnlyDictionary<Guid, decimal>? conduiteConseil = null, decimal? coefficientConduite = null) =>
            MoteurBulletin.Calculer(new EntreeCalculBulletin(
                modele.Calcul, Eleves, Matieres, Evaluations, Notes, conduiteParDefaut, conduiteConseil, coefficientConduite));
    }

    private static ReglesCalculBulletin College => ModelesBulletinPrets.CollegeLycee.Calcul;

    [Fact]
    public void Bulletin_1_CES_Ibil_total_296_625_et_moyenne_10_99()
    {
        var classe = new Classe();
        var eleve = classe.Eleve();
        void Matiere(string nom, decimal coef, decimal notesClasse, decimal? composition)
        {
            var m = classe.Matiere(nom, coef);
            classe.NoteSimple(eleve, m, CategorieEvaluation.Devoir, notesClasse);
            if (composition.HasValue)
            {
                classe.NoteSimple(eleve, m, CategorieEvaluation.Composition, composition.Value);
            }
        }

        Matiere("Français", 3, 9, 13);
        Matiere("Philosophie", 2, 9, 12);
        Matiere("Histoire", 1, 7, 7);
        Matiere("Géographie", 1, 8, 8);
        Matiere("Anglais", 2, 13, 11.75m);
        Matiere("Sciences physiques", 5, 11, 15);
        Matiere("SVT", 5, 12, 12);
        Matiere("EF", 1, 14, 12);
        Matiere("EPS", 1, 10, null);
        var conduite = classe.Matiere("Conduite", 1, NatureMatiere.Conduite);
        classe.Note(eleve, classe.Evaluation(conduite, CategorieEvaluation.Autre), 18);

        // Mathématiques : notes de classe 8 = un devoir à 6/20 et une interrogation à 5/10 (10/20).
        var maths = classe.Matiere("Mathématiques", 5);
        classe.NoteSimple(eleve, maths, CategorieEvaluation.Devoir, 6);
        classe.Note(eleve, classe.Evaluation(maths, CategorieEvaluation.Interrogation, bareme: 10), 5);
        classe.NoteSimple(eleve, maths, CategorieEvaluation.Composition, 6.75m);

        var resultat = classe.Calculer(ModelesBulletinPrets.CollegeLycee).Eleve(eleve)!;

        Assert.Equal(296.625m, resultat.TotalPoints);
        Assert.Equal(27m, resultat.TotalCoefficients);
        Assert.Equal("10,99", MoteurBulletin.Format(resultat.MoyenneGenerale!.Value));
        Assert.Equal(7.375m, resultat.Lignes.Single(l => l.Nom == "Mathématiques").Moyenne);
        Assert.Equal(18m, resultat.Lignes.Single(l => l.Nom == "Conduite").Points);
    }

    [Fact]
    public void Les_points_restent_exacts_l_arrondi_ne_se_fait_qu_a_l_affichage()
    {
        var classe = new Classe();
        var eleve = classe.Eleve();
        var anglais = classe.Matiere("Anglais", 2);
        classe.NoteSimple(eleve, anglais, CategorieEvaluation.Devoir, 13);
        classe.NoteSimple(eleve, anglais, CategorieEvaluation.Composition, 11.75m);

        var ligne = classe.Calculer(ModelesBulletinPrets.CollegeLycee).Eleve(eleve)!.Lignes.Single();

        Assert.Equal(12.375m, ligne.Moyenne);
        Assert.Equal(24.75m, ligne.Points);
    }

    [Fact]
    public void Une_composante_absente_est_ignoree_dans_le_modele_college()
    {
        var classe = new Classe();
        var eleve = classe.Eleve();
        var eps = classe.Matiere("EPS", 1, NatureMatiere.Eps);
        classe.NoteSimple(eleve, eps, CategorieEvaluation.Pratique, 10);

        var ligne = classe.Calculer(ModelesBulletinPrets.CollegeLycee).Eleve(eleve)!.Lignes.Single();

        Assert.Equal(10m, ligne.Moyenne);
        Assert.Null(ligne.Composantes.Single(c => c.Code == "COMPO").Moyenne);
    }

    [Fact]
    public void Une_composante_absente_compte_zero_si_le_modele_le_demande()
    {
        var classe = new Classe();
        var eleve = classe.Eleve();
        var eps = classe.Matiere("EPS", 1);
        classe.NoteSimple(eleve, eps, CategorieEvaluation.Devoir, 10);
        var modele = ModelesBulletinPrets.CollegeLycee with
        {
            Calcul = College with { ComposanteAbsente = RegleComposanteAbsente.CompteZero },
        };

        Assert.Equal(5m, classe.Calculer(modele).Eleve(eleve)!.Lignes.Single().Moyenne);
    }

    [Fact]
    public void Bulletin_2_EPP_Aigle_total_115_5_moyenne_4_44_et_EPS_NC_compte_zero()
    {
        var classe = new Classe();
        var eleve = classe.Eleve();
        void Matiere(string nom, decimal coef, decimal note, NatureMatiere nature = NatureMatiere.Normale) =>
            classe.NoteSimple(eleve, classe.Matiere(nom, coef, nature), CategorieEvaluation.Devoir, note);

        Matiere("Français", 2, 3.5m);
        Matiere("Anglais", 2, 0);
        Matiere("Mathématiques générales", 2, 4.75m);
        Matiere("Monde contemporain", 2, 15);
        Matiere("Droit", 2, 12.5m);
        Matiere("Économie générale", 2, 0);
        Matiere("Correspondance commerciale", 2, 0);
        Matiere("Comptabilité générale", 6, 0);
        Matiere("Vie et organisation des entreprises", 2, 0);
        Matiere("Informatique bureautique", 2, 15.5m);
        classe.Matiere("Éducation physique et sportive", 1, NatureMatiere.Eps);
        Matiere("Conduite", 1, 13, NatureMatiere.Conduite);

        var resultat = classe.Calculer(ModelesBulletinPrets.FormationProfessionnelle).Eleve(eleve)!;

        Assert.Equal(115.5m, resultat.TotalPoints);
        Assert.Equal(26m, resultat.TotalCoefficients);
        Assert.Equal("4,44", MoteurBulletin.Format(resultat.MoyenneGenerale!.Value));
        var eps = resultat.Lignes.Single(l => l.Nature == NatureMatiere.Eps);
        Assert.True(eps.NonClasse);
        Assert.True(eps.CompteDansTotal);
        Assert.Equal(0m, eps.Points);
        Assert.False(resultat.Lignes.Single(l => l.Nom == "Anglais").NonClasse); // un vrai 0, distinct de « NC »
        Assert.Equal(1, resultat.Rang!.Value.Valeur); // Travail 8 : le bulletin professionnel est classé (un seul élève : 1er)
    }

    [Fact]
    public void Bulletin_2_moyenne_annuelle_6_79_avec_MS1_9_14()
    {
        var annuelle = MoteurBulletin.CalculerMoyenneAnnuelle(ModelesBulletinPrets.FormationProfessionnelle.Calcul, [9.14m, 4.44m]);

        Assert.Equal("6,79", MoteurBulletin.Format(annuelle!.Value));
    }

    [Fact]
    public void Moyenne_annuelle_ponderee_et_periode_manquante()
    {
        var regles = College with { MoyenneAnnuelle = ModeMoyenneAnnuelle.Ponderee, PoidsPeriodes = [1m, 2m, 2m] };

        Assert.Equal(12m, MoteurBulletin.CalculerMoyenneAnnuelle(regles, [8m, 12m, 14m]));
        Assert.Null(MoteurBulletin.CalculerMoyenneAnnuelle(regles, [8m, null, 14m]));
        Assert.Null(MoteurBulletin.CalculerMoyenneAnnuelle(College with { MoyenneAnnuelle = ModeMoyenneAnnuelle.Aucune }, [8m, 12m]));
    }

    [Fact]
    public void Une_matiere_sans_note_est_NC_et_retiree_du_total_dans_le_modele_college()
    {
        var classe = new Classe();
        var eleve = classe.Eleve();
        classe.NoteSimple(eleve, classe.Matiere("Français", 2), CategorieEvaluation.Devoir, 12);
        classe.Matiere("Latin", 3);

        var resultat = classe.Calculer(ModelesBulletinPrets.CollegeLycee).Eleve(eleve)!;

        Assert.Equal(2m, resultat.TotalCoefficients);
        Assert.Equal(12m, resultat.MoyenneGenerale);
        Assert.True(resultat.Lignes.Single(l => l.Nom == "Latin").NonClasse);
    }

    [Fact]
    public void Une_matiere_facultative_sans_note_ne_compte_jamais()
    {
        var classe = new Classe();
        var eleve = classe.Eleve();
        classe.NoteSimple(eleve, classe.Matiere("Français", 2), CategorieEvaluation.Devoir, 12);
        classe.Matiere("Musique", 1, NatureMatiere.Facultative);

        var resultat = classe.Calculer(ModelesBulletinPrets.FormationProfessionnelle).Eleve(eleve)!;

        Assert.Equal(2m, resultat.TotalCoefficients);
        Assert.Equal(12m, resultat.MoyenneGenerale);
    }

    [Fact]
    public void Absent_compte_zero_et_non_note_est_exclu()
    {
        var classe = new Classe();
        var eleve = classe.Eleve();
        var maths = classe.Matiere("Mathématiques", 1);
        classe.NoteSimple(eleve, maths, CategorieEvaluation.Devoir, 16);
        classe.Note(eleve, classe.Evaluation(maths, CategorieEvaluation.Devoir), null, absent: true);
        classe.Note(eleve, classe.Evaluation(maths, CategorieEvaluation.Devoir), null);

        Assert.Equal(8m, classe.Calculer(ModelesBulletinPrets.CollegeLycee).Eleve(eleve)!.MoyenneGenerale);
    }

    [Fact]
    public void Un_coefficient_manquant_bloque_le_calcul_et_nomme_la_matiere()
    {
        var classe = new Classe();
        var eleve = classe.Eleve();
        classe.NoteSimple(eleve, classe.Matiere("Informatique", null), CategorieEvaluation.Devoir, 12);
        classe.NoteSimple(eleve, classe.Matiere("Français", 2), CategorieEvaluation.Devoir, 12);

        var resultat = classe.Calculer(ModelesBulletinPrets.CollegeLycee);

        Assert.False(resultat.EstCalculable);
        Assert.Equal(["Informatique"], resultat.MatieresSansCoefficient);
        Assert.Empty(resultat.Eleves);
    }

    [Fact]
    public void Une_evaluation_hors_composante_est_signalee_et_ne_compte_pas()
    {
        var classe = new Classe();
        var eleve = classe.Eleve();
        var maths = classe.Matiere("Mathématiques", 1);
        classe.NoteSimple(eleve, maths, CategorieEvaluation.Devoir, 12);
        classe.Note(eleve, classe.Evaluation(maths, CategorieEvaluation.Autre, libelle: "Exposé"), 2);

        var resultat = classe.Calculer(ModelesBulletinPrets.CollegeLycee);

        Assert.Equal(["Exposé"], resultat.EvaluationsHorsComposante);
        Assert.Equal(12m, resultat.Eleve(eleve)!.MoyenneGenerale);
    }

    [Fact]
    public void Rangs_ex_aequo_effectif_et_statistiques_sans_les_eleves_partis()
    {
        var classe = new Classe();
        var maths = classe.Matiere("Mathématiques", 1);
        var a = classe.Eleve();
        var b = classe.Eleve();
        var c = classe.Eleve();
        var d = classe.Eleve();
        var parti = classe.Eleve(classable: false);
        foreach (var (eleve, note) in new[] { (a, 15m), (b, 12m), (c, 12m), (d, 9m), (parti, 20m) })
        {
            classe.NoteSimple(eleve, maths, CategorieEvaluation.Devoir, note);
        }

        var resultat = classe.Calculer(ModelesBulletinPrets.CollegeLycee);

        Assert.Equal(new Rang(1, false), resultat.Eleve(a)!.Rang);
        Assert.Equal(new Rang(2, true), resultat.Eleve(b)!.Rang);
        Assert.Equal(new Rang(2, true), resultat.Eleve(c)!.Rang);
        Assert.Equal(new Rang(4, false), resultat.Eleve(d)!.Rang);
        Assert.Null(resultat.Eleve(parti)!.Rang);
        Assert.Equal(20m, resultat.Eleve(parti)!.MoyenneGenerale);
        Assert.Equal(4, resultat.Effectif);
        Assert.Equal(15m, resultat.PlusForte);
        Assert.Equal(9m, resultat.PlusFaible);
        Assert.Equal(12m, resultat.MoyenneClasse);
        Assert.Equal(new Rang(2, true), resultat.Eleve(b)!.Lignes.Single().Rang);
        Assert.Equal(15m, resultat.Matieres.Single().PlusForte);
    }

    [Fact]
    public void Distinction_la_plus_haute_atteinte_avec_conduite_minimale()
    {
        var regles = College with
        {
            Distinctions = [new DefinitionDistinction("Tableau d'honneur", 12m), new DefinitionDistinction("Félicitations", 16m, ConduiteMinimale: 14m)],
        };

        Assert.Equal("Félicitations", MoteurBulletin.ProposerDistinction(regles, 16.5m, 15m));
        Assert.Equal("Tableau d'honneur", MoteurBulletin.ProposerDistinction(regles, 16.5m, 10m));
        Assert.Equal("Tableau d'honneur", MoteurBulletin.ProposerDistinction(regles, 11.996m, null)); // affichée 12,00
        Assert.Null(MoteurBulletin.ProposerDistinction(regles, 11.99m, null));
    }

    [Fact]
    public void Decision_proposee_au_seuil_du_modele_sinon_des_parametres()
    {
        Assert.Equal("Passe", MoteurBulletin.ProposerDecision(College, 9.996m, 10m));
        Assert.Equal("Redouble", MoteurBulletin.ProposerDecision(College, 9.99m, 10m));
        Assert.Equal("Redouble", MoteurBulletin.ProposerDecision(College with { SeuilDecision = 12m }, 11m, 10m));
        Assert.Null(MoteurBulletin.ProposerDecision(College, null, 10m));
    }

    [Fact]
    public void Appreciation_suggeree_d_apres_l_echelle_du_modele()
    {
        var presentation = ModelesBulletinPrets.CollegeLycee.Presentation;

        Assert.Equal("Passable", MoteurBulletin.SuggererAppreciation(presentation, 11m));
        Assert.Equal("Très bien", MoteurBulletin.SuggererAppreciation(presentation, 17m));
        Assert.Null(MoteurBulletin.SuggererAppreciation(ModelesBulletinPrets.FormationProfessionnelle.Presentation, 17m));
    }

    [Fact]
    public void Le_detail_du_calcul_explique_la_moyenne_de_la_matiere()
    {
        var classe = new Classe();
        var eleve = classe.Eleve();
        var francais = classe.Matiere("Français", 3);
        classe.Note(eleve, classe.Evaluation(francais, CategorieEvaluation.Devoir, libelle: "Devoir 1"), 9);
        classe.Note(eleve, classe.Evaluation(francais, CategorieEvaluation.Composition, libelle: "Composition"), 13);

        var detail = classe.Calculer(ModelesBulletinPrets.CollegeLycee).Eleve(eleve)!.Lignes.Single().Detail;

        Assert.Contains("Devoir 1 : 9/20", detail);
        Assert.Contains("= 11,00", detail);
    }

    [Fact]
    public void La_definition_se_relit_a_l_identique_et_un_texte_illisible_ou_futur_est_refuse()
    {
        var json = ModelesBulletinPrets.CollegeLycee.Serialiser();
        var relu = DefinitionModeleBulletin.Lire(json)!;

        Assert.Equal(json, relu.Serialiser());
        Assert.Contains("\"Composition\"", json); // énumérations écrites en toutes lettres
        Assert.Null(DefinitionModeleBulletin.Lire("{pas du json"));
        Assert.Null(DefinitionModeleBulletin.Lire(null));
        Assert.Null(DefinitionModeleBulletin.Lire((ModelesBulletinPrets.CollegeLycee with { VersionSchema = 99 }).Serialiser()));
    }

    [Theory]
    [InlineData("COMP", "Composition", CategorieEvaluation.Composition)]
    [InlineData("EXA", "Examen blanc", CategorieEvaluation.Examen)]
    [InlineData("DEV", "Devoir surveillé", CategorieEvaluation.Devoir)]
    [InlineData("CC", "Contrôle continu", CategorieEvaluation.Devoir)]
    [InlineData("INT", "Interrogation", CategorieEvaluation.Interrogation)]
    [InlineData("TP", "Travaux pratiques", CategorieEvaluation.Pratique)]
    [InlineData("X1", "Composition du trimestre", CategorieEvaluation.Composition)]
    [InlineData("ORAL", "Exposé oral", CategorieEvaluation.Devoir)]
    public void Classement_provisoire_d_un_type_par_son_code_puis_son_libelle(string code, string libelle, CategorieEvaluation attendue)
    {
        // Un type non reconnu compte dans les notes de classe, comme avant : aucune note ne cesse de compter.
        Assert.Equal(attendue, ClassementProvisoire.Categorie(code, libelle));
    }

    [Theory]
    [InlineData("Conduite", NatureMatiere.Conduite)]
    [InlineData("EPS", NatureMatiere.Eps)]
    [InlineData("E.P.S.", NatureMatiere.Eps)]
    [InlineData("Éducation physique et sportive", NatureMatiere.Eps)]
    [InlineData("Mathématiques", NatureMatiere.Normale)]
    public void Classement_provisoire_d_une_matiere_par_son_nom(string nom, NatureMatiere attendue)
    {
        Assert.Equal(attendue, ClassementProvisoire.Nature(nom));
    }

    [Fact]
    public void Les_modeles_prets_sont_valides()
    {
        Assert.True(ReglesModeleBulletin.Valider(ModelesBulletinPrets.NomCollegeLycee, ModelesBulletinPrets.CollegeLycee, []).EstValide);
        Assert.True(ReglesModeleBulletin.Valider(ModelesBulletinPrets.NomFormationProfessionnelle, ModelesBulletinPrets.FormationProfessionnelle, []).EstValide);
    }

    [Fact]
    public void Validation_du_modele_nom_unique_categories_et_seuils()
    {
        var modele = ModelesBulletinPrets.CollegeLycee;

        Assert.NotNull(ReglesModeleBulletin.Valider("collège", modele, ["Collège"]).Erreur(ReglesModeleBulletin.ChampNom));
        Assert.NotNull(ReglesModeleBulletin.Valider(" ", modele, []).Erreur(ReglesModeleBulletin.ChampNom));

        var categorieDouble = modele with
        {
            Calcul = College with
            {
                Composantes = [.. College.Composantes, new DefinitionComposante("X", "Autres devoirs", [CategorieEvaluation.Devoir], 1m)],
            },
        };
        Assert.Equal(
            "Une catégorie d'évaluation ne peut appartenir qu'à une seule composante.",
            ReglesModeleBulletin.Valider("M", categorieDouble, []).Erreur(ReglesModeleBulletin.ChampComposantes));

        var sansComposante = modele with { Calcul = College with { Composantes = [] } };
        Assert.NotNull(ReglesModeleBulletin.Valider("M", sansComposante, []).Erreur(ReglesModeleBulletin.ChampComposantes));

        var poidsNul = modele with { Calcul = College with { Composantes = [College.Composantes[0] with { Poids = 0m }] } };
        Assert.NotNull(ReglesModeleBulletin.Valider("M", poidsNul, []).Erreur(ReglesModeleBulletin.ChampComposantes));

        var seuilsDecroissants = modele with
        {
            Calcul = College with { Distinctions = [new DefinitionDistinction("A", 14m), new DefinitionDistinction("B", 12m)] },
        };
        Assert.NotNull(ReglesModeleBulletin.Valider("M", seuilsDecroissants, []).Erreur(ReglesModeleBulletin.ChampDistinctions));

        var enteteTropLong = modele with
        {
            Presentation = modele.Presentation with { LignesEntete = [new string('x', 81)] },
        };
        Assert.NotNull(ReglesModeleBulletin.Valider("M", enteteTropLong, []).Erreur(ReglesModeleBulletin.ChampEntete));
    }

    // ---------- Conduite par défaut (spec 2026-11-06) ----------

    /// <summary>Une matière à 12 (coefficient 2) et une conduite (coefficient 1) notée 9 par une évaluation.</summary>
    private static (Classe Classe, Guid Eleve) ClasseAvecConduite()
    {
        var classe = new Classe();
        var eleve = classe.Eleve();
        var maths = classe.Matiere("Mathématiques", 2);
        classe.NoteSimple(eleve, maths, CategorieEvaluation.Devoir, 12);
        var conduite = classe.Matiere("Conduite", 1, NatureMatiere.Conduite);
        classe.Note(eleve, classe.Evaluation(conduite, CategorieEvaluation.Autre), 9);
        return (classe, eleve);
    }

    [Fact]
    public void Sans_conduite_par_defaut_le_calcul_ne_change_pas()
    {
        var (classe, eleve) = ClasseAvecConduite();

        var resultat = classe.Calculer(ModelesBulletinPrets.FormationProfessionnelle, null, new Dictionary<Guid, decimal> { [eleve] = 5m }).Eleve(eleve)!;

        Assert.Equal(9m, resultat.Lignes.Single(l => l.Nature == NatureMatiere.Conduite).Moyenne);
        Assert.Equal(11m, resultat.MoyenneGenerale); // (12×2 + 9) ÷ 3
        Assert.Null(resultat.Conduite);
    }

    [Fact]
    public void Avec_une_conduite_par_defaut_l_eleve_la_recoit_hors_des_matieres_et_la_matiere_conduite_est_ignoree()
    {
        var (classe, eleve) = ClasseAvecConduite();

        var resultat = classe.Calculer(ModelesBulletinPrets.FormationProfessionnelle, 18m).Eleve(eleve)!;

        Assert.DoesNotContain(resultat.Lignes, l => l.Nature == NatureMatiere.Conduite);
        Assert.NotNull(resultat.Conduite);
        Assert.Equal(18m, resultat.Conduite.Moyenne);
        Assert.Equal(1m, resultat.Conduite.Coefficient);
        Assert.Equal("18,00 (note par défaut)", resultat.Conduite.Detail);
        Assert.Equal(14m, resultat.MoyenneGenerale); // (12×2 + 18×1) ÷ 3
        Assert.Equal(3m, resultat.TotalCoefficients);
    }

    [Fact]
    public void La_note_du_conseil_remplace_le_defaut()
    {
        var (classe, eleve) = ClasseAvecConduite();

        var resultat = classe.Calculer(ModelesBulletinPrets.FormationProfessionnelle, 18m, new Dictionary<Guid, decimal> { [eleve] = 12m }).Eleve(eleve)!;

        Assert.Equal(12m, resultat.Conduite!.Moyenne);
        Assert.Equal("12,00 (fixée au conseil de classe)", resultat.Conduite.Detail);
        Assert.Equal(12m, resultat.MoyenneGenerale);
    }

    [Fact]
    public void Une_note_du_conseil_ne_depasse_jamais_un_defaut_baisse_depuis()
    {
        var (classe, eleve) = ClasseAvecConduite();

        var resultat = classe.Calculer(ModelesBulletinPrets.FormationProfessionnelle, 16m, new Dictionary<Guid, decimal> { [eleve] = 17m }).Eleve(eleve)!;

        Assert.Equal(16m, resultat.Conduite!.Moyenne);
    }

    [Fact]
    public void Un_niveau_sans_matiere_conduite_recoit_la_conduite_automatique()
    {
        var classe = new Classe();
        var eleve = classe.Eleve();
        classe.NoteSimple(eleve, classe.Matiere("Mathématiques", 2), CategorieEvaluation.Devoir, 12);

        var resultat = classe.Calculer(ModelesBulletinPrets.FormationProfessionnelle, 18m).Eleve(eleve)!;

        Assert.Equal(18m, resultat.Conduite!.Moyenne);
        Assert.Equal(14m, resultat.MoyenneGenerale); // (12×2 + 18×1) ÷ 3
    }

    [Fact]
    public void Le_coefficient_de_la_conduite_pese_dans_la_moyenne_generale()
    {
        var classe = new Classe();
        var eleve = classe.Eleve();
        classe.NoteSimple(eleve, classe.Matiere("Mathématiques", 2), CategorieEvaluation.Devoir, 12);

        var resultat = classe.Calculer(ModelesBulletinPrets.FormationProfessionnelle, 18m, coefficientConduite: 2m).Eleve(eleve)!;

        Assert.Equal(2m, resultat.Conduite!.Coefficient);
        Assert.Equal(36m, resultat.Conduite.Points);
        Assert.Equal(60m, resultat.TotalPoints);
        Assert.Equal(15m, resultat.MoyenneGenerale); // (12×2 + 18×2) ÷ 4
    }

    [Fact]
    public void Un_eleve_sans_aucune_note_n_a_ni_moyenne_ni_rang_malgre_la_conduite()
    {
        var classe = new Classe();
        var note = classe.Eleve();
        var sansNote = classe.Eleve();
        classe.NoteSimple(note, classe.Matiere("Mathématiques", 2), CategorieEvaluation.Devoir, 12);

        var resultat = classe.Calculer(ModelesBulletinPrets.CollegeLycee, 18m);

        Assert.Null(resultat.Eleve(sansNote)!.MoyenneGenerale);
        Assert.Null(resultat.Eleve(sansNote)!.Rang);
        Assert.Equal(1, resultat.Effectif);
    }

    [Fact]
    public void Une_matiere_conduite_sans_coefficient_ne_bloque_pas_quand_la_conduite_est_automatique()
    {
        var classe = new Classe();
        var eleve = classe.Eleve();
        classe.NoteSimple(eleve, classe.Matiere("Mathématiques", 2), CategorieEvaluation.Devoir, 12);
        var conduite = classe.Matiere("Conduite", null, NatureMatiere.Conduite);
        classe.Note(eleve, classe.Evaluation(conduite, CategorieEvaluation.Autre), 9);

        var resultat = classe.Calculer(ModelesBulletinPrets.FormationProfessionnelle, 18m);

        Assert.True(resultat.EstCalculable);
        Assert.Equal(14m, resultat.Eleve(eleve)!.MoyenneGenerale);
    }

    [Fact]
    public void La_conduite_retenue_compte_pour_une_distinction_a_conduite_minimale()
    {
        var (classe, eleve) = ClasseAvecConduite();
        classe.NoteSimple(eleve, classe.Matieres[0].Id, CategorieEvaluation.Devoir, 20); // mathématiques : 16 de moyenne
        var modele = ModelesBulletinPrets.CollegeLycee with
        {
            Calcul = College with { Distinctions = [new DefinitionDistinction("Félicitations", 14m, ConduiteMinimale: 14m)] },
        };

        Assert.Null(classe.Calculer(modele, 18m, new Dictionary<Guid, decimal> { [eleve] = 10m }).Eleve(eleve)!.DistinctionProposee);
        Assert.Equal("Félicitations", classe.Calculer(modele, 18m).Eleve(eleve)!.DistinctionProposee);
    }

    // ---------- Travail 21 : poids des évaluations et détail du calcul ----------

    private static ComposanteDetaillee ComposanteDevoirs(ResultatCalculBulletin r, Guid eleve) =>
        r.Eleve(eleve)!.Lignes.Single().Decomposition!.Single(c => c.Notes.Count > 0);

    [Fact]
    public void Travail21_une_note_de_poids_2_compte_deux_fois()
    {
        var classe = new Classe();
        var eleve = classe.Eleve();
        var m = classe.Matiere("Maths", 2);
        classe.Note(eleve, classe.Evaluation(m, CategorieEvaluation.Devoir, coefficient: 1m), 10m);
        classe.Note(eleve, classe.Evaluation(m, CategorieEvaluation.Devoir, coefficient: 2m), 16m);

        var composante = ComposanteDevoirs(classe.Calculer(ModelesBulletinPrets.CollegeLycee), eleve);

        Assert.Equal(14m, composante.Moyenne); // (10 + 16 × 2) ÷ 3
        Assert.Equal([1m, 2m], composante.Notes.Select(n => n.Poids));
    }

    [Fact]
    public void Travail21_30_sur_40_vaut_15_sur_20()
    {
        var classe = new Classe();
        var eleve = classe.Eleve();
        var m = classe.Matiere("Maths", 1);
        classe.Note(eleve, classe.Evaluation(m, CategorieEvaluation.Devoir, bareme: 40m), 30m);

        var note = ComposanteDevoirs(classe.Calculer(ModelesBulletinPrets.CollegeLycee), eleve).Notes.Single();

        Assert.Equal(15m, note.SurVingt);
        Assert.Equal(40m, note.Bareme);
    }

    [Fact]
    public void Travail21_en_moyenne_simple_les_poids_ne_comptent_pas()
    {
        var classe = new Classe();
        var eleve = classe.Eleve();
        var m = classe.Matiere("Maths", 1);
        classe.Note(eleve, classe.Evaluation(m, CategorieEvaluation.Devoir, coefficient: 1m), 10m);
        classe.Note(eleve, classe.Evaluation(m, CategorieEvaluation.Devoir, coefficient: 2m), 16m);
        var modele = ModelesBulletinPrets.CollegeLycee;
        modele = modele with { Calcul = modele.Calcul with { MoyenneComposante = ModeMoyenneComposante.Simple } };

        var composante = ComposanteDevoirs(classe.Calculer(modele), eleve);

        Assert.Equal(13m, composante.Moyenne);
        Assert.All(composante.Notes, n => Assert.Equal(1m, n.Poids));
    }

    [Fact]
    public void Travail21_le_detail_redonne_la_moyenne_de_la_colonne()
    {
        var classe = new Classe();
        var eleve = classe.Eleve();
        var m = classe.Matiere("Maths", 3);
        classe.Note(eleve, classe.Evaluation(m, CategorieEvaluation.Devoir, coefficient: 2m), 12m);
        classe.Note(eleve, classe.Evaluation(m, CategorieEvaluation.Interrogation, bareme: 10m), 7m);
        classe.Note(eleve, classe.Evaluation(m, CategorieEvaluation.Composition), null, absent: true);

        var ligne = classe.Calculer(ModelesBulletinPrets.CollegeLycee).Eleve(eleve)!.Lignes.Single();
        var retenues = ligne.Decomposition!.Where(c => c.Retenue && c.Moyenne is not null).ToList();

        // Chaque composante redonnée par le détail : moyenne pondérée de ses notes sur 20.
        foreach (var c in retenues)
        {
            Assert.Equal(c.Moyenne, c.Notes.Sum(n => n.SurVingt * n.Poids) / c.Notes.Sum(n => n.Poids));
        }

        // La moyenne de la matière : moyenne pondérée des composantes retenues, comme la colonne.
        Assert.Equal(ligne.Moyenne, retenues.Sum(c => c.Moyenne!.Value * c.Poids) / retenues.Sum(c => c.Poids));
        Assert.Contains(retenues.SelectMany(c => c.Notes), n => n.Absent && n.SurVingt == 0m);
    }

    /// <summary>RAPPORT.md §224 : Awa a quitté une autre classe pour celle-ci. Une évaluation de son ancienne classe compte si elle y a
    /// une note et si la matière est celle de la classe ; une évaluation de la classe compte toujours.</summary>
    [Fact]
    public void Les_evaluations_d_une_autre_classe_comptent_seulement_pour_l_eleve_venu_et_dans_les_matieres_de_la_classe()
    {
        var (classe, autre, maths, espagnol, awa, reste) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        HashSet<Guid> matieres = [maths], eleves = [awa];

        Assert.True(MoteurBulletin.EvaluationRetenue(classe, espagnol, [], classe, matieres, eleves));
        Assert.True(MoteurBulletin.EvaluationRetenue(autre, maths, [reste, awa], classe, matieres, eleves));
        Assert.False(MoteurBulletin.EvaluationRetenue(autre, maths, [reste], classe, matieres, eleves));
        Assert.False(MoteurBulletin.EvaluationRetenue(autre, espagnol, [awa], classe, matieres, eleves));
    }
}

