using System;
using System.Collections.Generic;
using System.Linq;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Documents;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Le bulletin montre ce que le conseil de classe a décidé et ce que les enseignants ont écrit (RAPPORT.md §121) : conduite, travail, distinction et
/// décision cochées d'après le conseil, appréciation générale dans le cadre du chef d'établissement, appréciation de chaque matière à la place de la suggestion
/// du modèle. Tant que le conseil n'a pas vu l'élève, la page garde les propositions automatiques. Même classe que le bulletin n° 1 : Ibrahim a 10,99 de
/// moyenne (aucune distinction proposée), Moussa 15,32 (« Encouragements » proposé).</summary>
public class ConstructeurDocumentBulletinConseilTests
{
    private static DecisionConseilApiDto Decision(
        Guid eleve, string? conduite = null, string? travail = null, string? distinction = null, string? decision = null, string? appreciation = null) =>
        new(Guid.NewGuid(), eleve, Guid.NewGuid(), Guid.NewGuid(), conduite, travail, distinction, decision, appreciation, null);

    private static DocumentBulletin Document(
        ApercuBulletinClasse apercu, Guid eleve, IEnumerable<DecisionConseilApiDto>? conseil = null,
        IReadOnlyDictionary<(Guid EleveId, Guid MatiereId), string>? appreciations = null, string? decisionSynthese = null)
    {
        var avec = apercu with { Conseil = conseil?.ToDictionary(d => d.EleveId), Appreciations = appreciations };
        return ConstructeurDocumentBulletin.Construire(ConstructeurDocumentBulletinTests.Entree(avec, eleve, decisionSynthese));
    }

    private static Guid Matiere(ApercuBulletinClasse apercu, Guid eleve, string nom) =>
        apercu.Resultat.Eleve(eleve)!.Lignes.Single(l => l.Nom == nom).MatiereId;

    private static IEnumerable<string> Cochees(IEnumerable<CaseACocher> cases) => cases.Where(c => c.Cochee).Select(c => c.Libelle);

    [Fact]
    public void Sans_conseil_les_cases_restent_vides_et_la_distinction_est_la_proposition()
    {
        var (apercu, eleve) = ConstructeurDocumentBulletinTests.Bulletin1();
        var moussa = apercu.Resultat.Eleves[1].EleveId;

        var ibrahim = Document(apercu, eleve).Blocs;
        var pourMoussa = Document(apercu, moussa).Blocs;

        Assert.Empty(Cochees(ibrahim.ConduiteComplete));
        Assert.Empty(Cochees(ibrahim.Travail));
        Assert.Equal(["Non inscrit"], Cochees(ibrahim.HonneurDroite));
        Assert.Equal(["Encouragements"], Cochees(pourMoussa.HonneurGauche));
    }

    [Fact]
    public void Le_conseil_coche_la_conduite_le_travail_la_distinction_et_la_decision()
    {
        var (apercu, eleve) = ConstructeurDocumentBulletinTests.Bulletin1();

        var document = Document(apercu, eleve, [Decision(eleve, "Passable", "Blâme", "Tableau d'honneur", "Redouble", "Doit fournir plus d'efforts.")]);

        Assert.Equal(["Passable"], Cochees(document.Blocs.ConduiteComplete));
        Assert.Equal(["Blâme"], Cochees(document.Blocs.Travail));
        Assert.Equal(["Inscrit"], Cochees(document.Blocs.HonneurDroite)); // « Tableau d'honneur » est la distinction la plus basse
        Assert.Empty(Cochees(document.Blocs.HonneurGauche));
        Assert.Equal(["Redouble"], Cochees(document.Blocs.Observations));
        Assert.Equal("Doit fournir plus d'efforts.", document.Signatures.AppreciationChef);
    }

    [Fact]
    public void Le_choix_du_conseil_se_reconnait_sans_tenir_compte_de_la_casse_ni_des_accents()
    {
        var (apercu, eleve) = ConstructeurDocumentBulletinTests.Bulletin1();

        var document = Document(apercu, eleve, [Decision(eleve, conduite: "passable", travail: "BLAME")]);

        Assert.Equal(["Passable"], Cochees(document.Blocs.ConduiteComplete));
        Assert.Equal(["Blâme"], Cochees(document.Blocs.Travail));
    }

    [Fact]
    public void Une_distinction_du_conseil_remplace_la_proposition()
    {
        var (apercu, eleve) = ConstructeurDocumentBulletinTests.Bulletin1();

        var document = Document(apercu, eleve, [Decision(eleve, distinction: "Félicitations")]);

        Assert.Equal(["Félicitations"], Cochees(document.Blocs.HonneurGauche));
        Assert.Empty(Cochees(document.Blocs.HonneurDroite));
    }

    [Fact]
    public void Un_conseil_sans_distinction_retire_celle_qui_etait_proposee()
    {
        var (apercu, _) = ConstructeurDocumentBulletinTests.Bulletin1();
        var moussa = apercu.Resultat.Eleves[1].EleveId; // « Encouragements » proposé

        var document = Document(apercu, moussa, [Decision(moussa, conduite: "Bien", distinction: null)]);

        Assert.Empty(Cochees(document.Blocs.HonneurGauche));
        Assert.Equal(["Non inscrit"], Cochees(document.Blocs.HonneurDroite));
    }

    [Fact]
    public void Le_conseil_d_un_autre_eleve_ne_change_rien()
    {
        var (apercu, eleve) = ConstructeurDocumentBulletinTests.Bulletin1();
        var moussa = apercu.Resultat.Eleves[1].EleveId;

        var document = Document(apercu, eleve, [Decision(moussa, "Mal", "Blâme", "Félicitations", "Exclu", "Autre élève.")]);

        Assert.Empty(Cochees(document.Blocs.ConduiteComplete));
        Assert.Empty(Cochees(document.Blocs.Observations));
        Assert.StartsWith("Résultats passables.", document.Signatures.AppreciationChef);
    }

    [Fact]
    public void Sans_appreciation_generale_du_conseil_celle_de_la_direction_reste()
    {
        var (apercu, eleve) = ConstructeurDocumentBulletinTests.Bulletin1();

        var document = Document(apercu, eleve, [Decision(eleve, conduite: "Bien")]);

        Assert.StartsWith("Résultats passables.", document.Signatures.AppreciationChef);
    }

    [Fact]
    public void Sans_decision_du_conseil_celle_du_bulletin_publie_reste()
    {
        var (apercu, eleve) = ConstructeurDocumentBulletinTests.Bulletin1();

        var document = Document(apercu, eleve, [Decision(eleve, conduite: "Bien")], decisionSynthese: "Passe");

        Assert.Equal(["Passe"], Cochees(document.Blocs.Observations));
    }

    [Fact]
    public void La_decision_du_conseil_passe_avant_celle_du_bulletin_publie()
    {
        var (apercu, eleve) = ConstructeurDocumentBulletinTests.Bulletin1();

        var document = Document(apercu, eleve, [Decision(eleve, decision: "Redouble")], decisionSynthese: "Passe");

        Assert.Equal(["Redouble"], Cochees(document.Blocs.Observations));
    }

    [Fact]
    public void L_appreciation_de_l_enseignant_remplace_la_suggestion_du_modele()
    {
        var (apercu, eleve) = ConstructeurDocumentBulletinTests.Bulletin1();
        var textes = new Dictionary<(Guid EleveId, Guid MatiereId), string> { [(eleve, Matiere(apercu, eleve, "Français"))] = "Très bon travail, à poursuivre." };

        var tableau = Document(apercu, eleve, appreciations: textes).Tableau;

        Assert.Equal("Très bon travail, à poursuivre.", tableau.Lignes.Single(l => l.Discipline == "Français").Appreciation);
        // Les autres matières gardent la suggestion de l'échelle du modèle.
        Assert.Equal("Très insuffisant", tableau.Lignes.Single(l => l.Discipline == "Histoire").Appreciation);
    }

    [Fact]
    public void Une_appreciation_blanche_laisse_la_suggestion()
    {
        var (apercu, eleve) = ConstructeurDocumentBulletinTests.Bulletin1();
        var textes = new Dictionary<(Guid EleveId, Guid MatiereId), string> { [(eleve, Matiere(apercu, eleve, "Français"))] = "   " };

        var tableau = Document(apercu, eleve, appreciations: textes).Tableau;

        Assert.Equal("Passable", tableau.Lignes.Single(l => l.Discipline == "Français").Appreciation);
    }

    [Fact]
    public void L_appreciation_d_un_autre_eleve_n_est_pas_reprise()
    {
        var (apercu, eleve) = ConstructeurDocumentBulletinTests.Bulletin1();
        var moussa = apercu.Resultat.Eleves[1].EleveId;
        var textes = new Dictionary<(Guid EleveId, Guid MatiereId), string> { [(moussa, Matiere(apercu, eleve, "Français"))] = "Pour Moussa." };

        var tableau = Document(apercu, eleve, appreciations: textes).Tableau;

        Assert.Equal("Passable", tableau.Lignes.Single(l => l.Discipline == "Français").Appreciation);
    }
}
