using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Validation;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Documents;
using GenieSoft.Client.Views.Documents;
using GenieSoft.Domain.Bulletins;
using GenieSoft.Domain.Enums;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// La page A4 du bulletin au modèle « Formation professionnelle » (RAPPORT.md §119), d'après la maquette validée
/// maquette-formation-pro.png : le bulletin réel n° 2 (EPP Aigle, MS2 4,44 ; MA 6,79 avec MS1 9,14) doit s'y lire comme sur la
/// maquette — une moyenne par matière, les points, les deux moyennes avec leur calcul, les appréciations en cases à cocher.
/// </summary>
public class ConstructeurDocumentBulletinProfessionnelTests
{
    private static readonly (string Nom, decimal Coefficient, decimal? Moyenne, NatureMatiere Nature, int Ordre)[] Matieres =
    [
        ("Français", 2, 3.5m, NatureMatiere.Normale, 0),
        ("Anglais", 2, 0m, NatureMatiere.Normale, 0),
        ("Mathématiques générales", 2, 4.75m, NatureMatiere.Normale, 0),
        ("Monde contemporain", 2, 15m, NatureMatiere.Normale, 0),
        ("Droit", 2, 12.5m, NatureMatiere.Normale, 0),
        ("Économie générale", 2, 0m, NatureMatiere.Normale, 0),
        ("Correspondance commerciale", 2, 0m, NatureMatiere.Normale, 0),
        ("Comptabilité générale", 6, 0m, NatureMatiere.Normale, 0),
        ("Vie et organisation des entreprises", 2, 0m, NatureMatiere.Normale, 0),
        ("Informatique bureautique", 2, 15.5m, NatureMatiere.Normale, 0),
        ("Éducation physique et sportive", 1, null, NatureMatiere.Eps, 1000),
        ("Conduite", 1, 13m, NatureMatiere.Conduite, 2000),
    ];

    /// <summary>La classe du bulletin 2 : une élève et le calcul du moteur avec le modèle « Formation professionnelle ».</summary>
    internal static (ApercuBulletinClasse Apercu, Guid EleveId) Bulletin2(
        DefinitionModeleBulletin? modele = null, int numeroPeriode = 2, int nombrePeriodes = 2, decimal? conduiteParDefaut = null)
    {
        modele ??= ModelesBulletinPrets.FormationProfessionnelle;
        var eleve = Guid.NewGuid();
        var matieres = new List<MatiereCalcul>();
        var evaluations = new List<EvaluationCalcul>();
        var notes = new List<NoteCalcul>();
        foreach (var (nom, coefficient, moyenne, nature, ordre) in Matieres)
        {
            var id = Guid.NewGuid();
            matieres.Add(new MatiereCalcul(id, nom, nature, coefficient, ordre));
            if (moyenne is { } valeur)
            {
                var evaluation = Guid.NewGuid();
                evaluations.Add(new EvaluationCalcul(evaluation, id, "Devoir", CategorieEvaluation.Devoir, 20m, 1m));
                notes.Add(new NoteCalcul(eleve, evaluation, valeur, false));
            }
        }

        var resultat = MoteurBulletin.Calculer(new EntreeCalculBulletin(
            modele.Calcul, [new EleveCalcul(eleve, true)], matieres, evaluations, notes, conduiteParDefaut));
        var ms2 = resultat.Eleve(eleve)!.MoyenneGenerale;
        var annuelle = MoteurBulletin.CalculerMoyenneAnnuelle(modele.Calcul, [9.14m, ms2]);

        return (new ApercuBulletinClasse(
            modele, resultat, numeroPeriode, nombrePeriodes,
            numeroPeriode == nombrePeriodes ? new Dictionary<Guid, decimal?> { [eleve] = annuelle } : new Dictionary<Guid, decimal?>(),
            new Dictionary<Guid, AssiduiteEleve>(), new HashSet<Guid>(), matieres.Select(m => m.Id).ToHashSet(),
            MoyennesPeriodes: numeroPeriode == nombrePeriodes
                ? new Dictionary<Guid, IReadOnlyList<decimal?>> { [eleve] = [9.14m, ms2] }
                : null), eleve);
    }

    internal static DocumentBulletin Document(ApercuBulletinClasse apercu, Guid eleve, string? decision = null)
    {
        var entree = ConstructeurDocumentBulletinTests.Entree(apercu, eleve, decision) with
        {
            Periode = new PeriodeNotationApiDto(Guid.NewGuid(), Guid.NewGuid(), "Semestre 2", new DateTime(2026, 2, 11), new DateTime(2026, 7, 10), false, true),
            CommentaireDirection = "Résultats faibles ; plus de sérieux et d'assiduité sont nécessaires.",
        };
        return ConstructeurDocumentBulletin.Construire(entree);
    }

    [Fact]
    public void Le_bulletin_2_se_lit_comme_sur_la_maquette()
    {
        var (apercu, eleve) = Bulletin2();

        var document = Document(apercu, eleve, decision: "Refusé(e)");

        Assert.True(document.EstProfessionnel);
        Assert.Equal("BULLETIN DE NOTES", document.Titre);
        Assert.Equal("Semestre 2 · Année scolaire 2025-2026", document.SousTitre);
        Assert.Equal("SOULEY", document.Identite.Nom);
        Assert.Equal("Ibrahim", document.Identite.Prenom);
        Assert.Equal("Terminale D", document.Identite.Classe);
        Assert.Equal("Semestre 2", document.Identite.Periode);

        var tableau = document.Tableau;
        Assert.Equal("MOYENNE DES DEVOIRS", tableau.LibelleComposante1);
        Assert.Equal("sur 20", tableau.SousTitreNotes);
        var francais = tableau.Lignes.Single(l => l.Discipline == "Français");
        Assert.Equal(("2", "3,50", "7,00"), (francais.Coefficient, francais.Moyenne, francais.Points));
        var maths = tableau.Lignes.Single(l => l.Discipline == "Mathématiques générales");
        Assert.Equal(("4,75", "9,50"), (maths.Moyenne, maths.Points));
        var compta = tableau.Lignes.Single(l => l.Discipline == "Comptabilité générale");
        Assert.Equal(("6", "0,00", "0,00"), (compta.Coefficient, compta.Moyenne, compta.Points));

        // EPS : « NC », 0 point, coefficient maintenu dans le total de 26.
        var eps = tableau.Lignes.Single(l => l.Discipline == "Éducation physique et sportive");
        Assert.Equal(("1", "NC", "0,00"), (eps.Coefficient, eps.Moyenne, eps.Points));
        Assert.True(eps.MoyenneNonClassee);
        Assert.Equal("26", tableau.TotalCoefficients);
        Assert.Equal("115,50", tableau.TotalPoints);

        // Les deux moyennes et leur calcul, comme sur la maquette.
        Assert.Equal("MOYENNE SEMESTRIELLE (MS2)", tableau.LibelleMoyennePeriode);
        Assert.Equal("MOYENNE SEMESTRIELLE", tableau.LibelleMoyennePeriodeCourt);
        Assert.Equal("4,44", tableau.MoyennePeriode);
        Assert.Equal("115,50 ÷ 26", tableau.FormulePeriode);
        Assert.Equal("MOYENNE ANNUELLE (MA)", tableau.LibelleMoyenneAnnuelle);
        Assert.Equal("6,79", tableau.MoyenneAnnuelle);
        Assert.Equal("(MS1 + MS2) ÷ 2 = (9,14 + 4,44) ÷ 2", tableau.FormuleAnnuelle);
        Assert.Equal(
            "Points = moyenne × coefficient  ·  NC : aucune note (non classé), compte 0 point, coefficient maintenu  ·  0,00 : note réellement obtenue.",
            tableau.Legende.Debut + tableau.Legende.Gras + tableau.Legende.Fin);

        // Appréciations : conduite et travail du modèle, décision cochée, observation de la direction.
        Assert.Equal(["Mauvaise", "Assez bonne", "Passable", "Bonne"], document.Blocs.ConduiteComplete.Select(c => c.Libelle));
        Assert.Equal(["Mauvais", "Assez bon", "Passable", "Bon"], document.Blocs.Travail.Select(c => c.Libelle));
        Assert.Equal(["Admis(e)", "Refusé(e)"], document.Blocs.Observations.Select(c => c.Libelle));
        Assert.Equal([false, true], document.Blocs.Observations.Select(c => c.Cochee));
        Assert.Equal("Résultats faibles ; plus de sérieux et d'assiduité sont nécessaires.", document.Signatures.AppreciationChef);
    }

    [Fact]
    public void Avant_la_derniere_periode_la_moyenne_annuelle_dit_quand_elle_sera_calculee()
    {
        var (apercu, eleve) = Bulletin2(numeroPeriode: 1);

        var tableau = Document(apercu, eleve).Tableau;

        Assert.Equal("—", tableau.MoyenneAnnuelle);
        Assert.Equal("MOYENNE SEMESTRIELLE (MS1)", tableau.LibelleMoyennePeriode);
        Assert.Equal("Calculée à la fin du 2e semestre", tableau.FormuleAnnuelle);
    }

    [Fact]
    public void Les_lignes_d_en_tete_du_modele_s_ecrivent_au_dessus_du_nom_de_l_ecole()
    {
        var modele = ModelesBulletinPrets.FormationProfessionnelle with
        {
            Presentation = ModelesBulletinPrets.FormationProfessionnelle.Presentation with
            {
                LignesEntete = ["ACADÉMIE INTERNATIONALE DE GESTION", "  ", "Formation professionnelle et technique"],
            },
        };
        var (apercu, eleve) = Bulletin2(modele);

        var entete = Document(apercu, eleve).Entete;

        Assert.Equal(["ACADÉMIE INTERNATIONALE DE GESTION", "Formation professionnelle et technique"], entete.Lignes);
        Assert.Equal("CES IBIL", entete.NomEcole);
    }

    [Fact]
    public void L_ordre_des_matieres_est_celui_choisi_par_l_ecole_puis_l_ordre_alphabetique()
    {
        var (apercu, eleve) = Bulletin2();

        var noms = Document(apercu, eleve).Tableau.Lignes.Select(l => l.Discipline).ToList();

        // Place 0 pour les matières ordinaires (alphabétique), puis l'EPS (1000), puis la conduite (2000).
        Assert.Equal("Anglais", noms[0]);
        Assert.Equal(["Éducation physique et sportive", "Conduite"], noms.TakeLast(2));
        var alphabetique = StringComparer.Create(System.Globalization.CultureInfo.GetCultureInfo("fr-FR"), true);
        Assert.Equal(noms.Take(10).OrderBy(n => n, alphabetique), noms.Take(10));
    }

    [Fact]
    public void Le_modele_college_lycee_garde_sa_mise_en_page()
    {
        var (apercu, eleve) = ConstructeurDocumentBulletinTests.Bulletin1();

        var document = ConstructeurDocumentBulletin.Construire(ConstructeurDocumentBulletinTests.Entree(apercu, eleve));

        Assert.False(document.EstProfessionnel);
        Assert.True(document.EstCollege);
        Assert.Equal("MOYENNE ANNUELLE", document.Tableau.LibelleMoyenneAnnuelle);
        Assert.Empty(document.Tableau.FormuleAnnuelle);
    }

    [Fact]
    public void Le_fichier_Word_professionnel_est_conforme_et_porte_les_textes_de_la_maquette()
    {
        var (apercu, eleve) = Bulletin2();
        using var memoire = new MemoryStream();

        GenerateurWordBulletins.Ecrire([Document(apercu, eleve, "Refusé(e)")], memoire, "Bulletin", new ImagesBulletinWord(null, null));

        memoire.Position = 0;
        using var docx = WordprocessingDocument.Open(memoire, false);
        var erreurs = new OpenXmlValidator(FileFormatVersions.Office2013).Validate(docx).ToList();
        Assert.True(erreurs.Count == 0, string.Join(Environment.NewLine, erreurs.Select(e => $"{e.Path?.XPath} : {e.Description}")));

        var texte = docx.MainDocumentPart!.Document.Body!.InnerText;
        Assert.Contains("BULLETIN DE NOTES", texte);
        Assert.Contains("Semestre 2 · Année scolaire 2025-2026", texte);
        Assert.Contains("MATIÈRES", texte);
        Assert.Contains("MOYENNE DES DEVOIRS", texte);
        Assert.Contains("POINTS", texte);
        Assert.Contains("MOYENNE SEMESTRIELLE (MS2)", texte);
        Assert.Contains("115,50 ÷ 26", texte);
        Assert.Contains("MOYENNE ANNUELLE (MA)", texte);
        Assert.Contains("(MS1 + MS2) ÷ 2 = (9,14 + 4,44) ÷ 2", texte);
        Assert.Contains("APPRÉCIATIONS", texte);
        Assert.Contains("CONDUITE", texte);
        Assert.Contains("DÉCISION", texte);
        Assert.Contains("☒ Refusé(e)", texte);
        Assert.Contains("OBSERVATION", texte);
        Assert.Contains("CACHET ET SIGNATURE", texte);
        Assert.Contains("Résultats faibles", texte);
        Assert.DoesNotContain("DISCIPLINES", texte);
    }

    /// <summary>Conduite automatique à 13 (coefficient 1) : elle quitte les matières pour la ligne grisée au-dessus du TOTAL, le calcul de
    /// la maquette ne change pas (115,50 ÷ 26), et le Word reste conforme.</summary>
    [Fact]
    public void La_conduite_automatique_est_une_ligne_a_part_dans_la_mise_en_page_professionnelle()
    {
        var (apercu, eleve) = Bulletin2(conduiteParDefaut: 13m);
        var document = Document(apercu, eleve);

        Assert.DoesNotContain(document.Tableau.Lignes, l => l.Discipline == "Conduite");
        Assert.Equal(("CONDUITE", "1", "13,00", "13,00"),
            (document.Tableau.Conduite!.Discipline, document.Tableau.Conduite.Coefficient, document.Tableau.Conduite.Moyenne, document.Tableau.Conduite.Points));
        Assert.Equal("115,50 ÷ 26", document.Tableau.FormulePeriode);

        using var memoire = new MemoryStream();
        GenerateurWordBulletins.Ecrire([document], memoire, "Bulletin", new ImagesBulletinWord(null, null));
        memoire.Position = 0;
        using var docx = WordprocessingDocument.Open(memoire, false);
        Assert.Empty(new OpenXmlValidator(FileFormatVersions.Office2013).Validate(docx));
        var textes = docx.MainDocumentPart!.Document.Body!.Descendants<DocumentFormat.OpenXml.Wordprocessing.Run>().Select(r => r.InnerText).ToList();
        Assert.True(textes.IndexOf("CONDUITE") < textes.IndexOf("TOTAL"), "La conduite doit précéder le TOTAL.");
    }

    [Fact]
    public void Une_page_professionnelle_tres_chargee_reste_conforme_dans_Word()
    {
        var (apercu, eleve) = Bulletin2();
        var document = Document(apercu, eleve);
        var chargee = document with
        {
            Tableau = document.Tableau with
            {
                Lignes = Enumerable.Range(1, 22)
                    .Select(i => new LigneDocumentBulletin(
                        $"Matière numéro {i} au nom volontairement assez long pour passer à la ligne", "2", "10,00", "—", "10,00", RangDocument.Aucun, string.Empty, "20,00"))
                    .ToList(),
            },
        };
        using var memoire = new MemoryStream();

        GenerateurWordBulletins.Ecrire([chargee], memoire, "Bulletin", new ImagesBulletinWord(null, null));

        memoire.Position = 0;
        using var docx = WordprocessingDocument.Open(memoire, false);
        Assert.Empty(new OpenXmlValidator(FileFormatVersions.Office2013).Validate(docx));
    }

    [AvaloniaFact]
    public async Task Le_rendu_choisit_la_page_selon_la_disposition_et_garde_la_taille_d_une_feuille_A4()
    {
        var hote = new Canvas { Width = 0, Height = 0, ClipToBounds = true };
        var fenetre = new Window { Width = 400, Height = 300, Content = new Grid { Children = { hote } } };
        fenetre.Show();
        var (apercu, eleve) = Bulletin2();
        var (apercu1, eleve1) = ConstructeurDocumentBulletinTests.Bulletin1();
        var documentCollege = ConstructeurDocumentBulletin.Construire(ConstructeurDocumentBulletinTests.Entree(apercu1, eleve1));

        var professionnelle = await RenduPageBulletin.AvecPageAsync(
            hote, Document(apercu, eleve), (page, _) => (page.GetType(), page.Bounds.Width, page.Bounds.Height));
        var college = await RenduPageBulletin.AvecPageAsync(
            hote, documentCollege, (page, _) => (page.GetType(), page.Bounds.Width, page.Bounds.Height));

        Assert.Equal(typeof(DocumentBulletinProView), professionnelle.Item1);
        Assert.Equal(typeof(DocumentBulletinView), college.Item1);
        Assert.Equal(794, professionnelle.Item2, 1);
        Assert.InRange(professionnelle.Item3, 1123, 1130); // la page tient sur une feuille : 12 matières, rien ne déborde
        fenetre.Close();
    }
}
