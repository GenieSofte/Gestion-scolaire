using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Regles;
using Xunit;

namespace GenieSoft.Domain.Tests;

/// <summary>Travail 24d : ce que permet chaque statut d'année (même règle au serveur et sur le poste).</summary>
public class Travail24ReglesStatutAnneeTests
{
    [Theory]
    [InlineData("paiement")]
    [InlineData("evaluation")]
    [InlineData("note")]
    [InlineData("presence")]
    public void En_preparation_on_ne_cree_ni_paiement_ni_note_ni_presence(string table) =>
        Assert.Equal(ReglesStatutAnnee.MessageEnPreparation, ReglesStatutAnnee.Refus(StatutAnneeScolaire.EnPreparation, table, creation: true));

    [Theory]
    [InlineData("classe")]
    [InlineData("inscription")]
    [InlineData("creneauedt")]
    [InlineData("grilletarifaire")]
    public void En_preparation_on_prepare_classes_preinscriptions_et_emploi_du_temps(string table) =>
        Assert.Null(ReglesStatutAnnee.Refus(StatutAnneeScolaire.EnPreparation, table, creation: true));

    [Fact]
    public void En_preparation_une_ligne_ancienne_est_toleree() =>
        Assert.Null(ReglesStatutAnnee.Refus(StatutAnneeScolaire.EnPreparation, "paiement", creation: false));

    [Fact]
    public void Cloturee_tout_est_refuse_sauf_le_reste_du()
    {
        Assert.Equal(AnneeScolaire.MessageAnneeCloturee, ReglesStatutAnnee.Refus(StatutAnneeScolaire.Cloturee, "note", creation: false));
        Assert.Equal(AnneeScolaire.MessageAnneeCloturee, ReglesStatutAnnee.Refus(StatutAnneeScolaire.Cloturee, "classe", creation: true));
        Assert.Null(ReglesStatutAnnee.Refus(StatutAnneeScolaire.Cloturee, "paiement", creation: true));
        // Une année passée se crée (historique), mais ne se modifie plus.
        Assert.Null(ReglesStatutAnnee.Refus(StatutAnneeScolaire.Cloturee, "anneescolaire", creation: true));
        Assert.Equal(AnneeScolaire.MessageAnneeCloturee, ReglesStatutAnnee.Refus(StatutAnneeScolaire.Cloturee, "anneescolaire", creation: false));
    }

    [Fact]
    public void En_cours_tout_est_permis() =>
        Assert.Null(ReglesStatutAnnee.Refus(StatutAnneeScolaire.EnCours, "paiement", creation: true));
}

public class Travail24EcoleNeuveTests
{
    [Fact]
    public void Ecole_neuve_sans_annee_en_cours_n_est_pas_bloquee() =>
        Assert.Null(ReglesStatutAnnee.Refus(StatutAnneeScolaire.EnPreparation, "paiement", creation: true, autreAnneeEnCours: false));
}
