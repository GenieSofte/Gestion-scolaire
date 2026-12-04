using System;
using System.Collections.Generic;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Travail 15 : règles d'affichage du tableau de bord (montants lisibles, phrase du jour, comparaison, classes à surveiller,
/// prochaine échéance, état de la synchronisation).</summary>
public class Travail15TableauDeBordTests
{
    [Theory]
    [InlineData(18_412_500, "18,4 M")]
    [InlineData(950_000, "950 k")]
    [InlineData(12_500, "12 500")]
    [InlineData(0, "0")]
    public void Les_montants_se_lisent_d_un_coup_d_oeil(decimal montant, string attendu) =>
        Assert.Equal(attendu, TableauDeBordViewModel.MontantCourt(montant));

    [Fact]
    public void Le_montant_exact_reste_disponible_en_info_bulle() =>
        Assert.Equal("18 412 500 FCFA", TableauDeBordViewModel.MontantExact(18_412_500));

    [Theory]
    [InlineData(0, "Tout est en ordre aujourd'hui.")]
    [InlineData(1, "1 point demande votre attention.")]
    [InlineData(3, "3 points demandent votre attention.")]
    public void La_phrase_du_jour_resume_la_situation(int points, string attendu) =>
        Assert.Equal(attendu, TableauDeBordViewModel.PhraseDuJour(points));

    [Theory]
    [InlineData(412, 400, "▲ 12 élèves de plus que l'an dernier")]
    [InlineData(399, 400, "▼ 1 élève de moins que l'an dernier")]
    [InlineData(400, 400, "Autant d'élèves que l'an dernier")]
    public void La_comparaison_dit_si_c_est_bien(int maintenant, int avant, string attendu) =>
        Assert.Equal(attendu, TableauDeBordViewModel.TexteComparaison(maintenant, avant));

    [Fact]
    public void Les_trois_classes_les_plus_remplies_sont_montrees_avec_la_capacite_par_defaut_si_besoin()
    {
        var a = Guid.NewGuid(); var b = Guid.NewGuid(); var c = Guid.NewGuid(); var d = Guid.NewGuid();
        var classes = new List<(Guid, string, int?)> { (a, "6e A", 40), (b, "5e B", null), (c, "4e C", 50), (d, "3e D", 30) };
        var effectifs = new Dictionary<Guid, int> { [a] = 42, [b] = 30, [c] = 10, [d] = 0 };

        var r = TableauDeBordViewModel.Surveiller(classes, effectifs, capaciteParDefaut: 60);

        Assert.Equal(["6e A", "5e B", "4e C"], [r[0].Nom, r[1].Nom, r[2].Nom]);
        Assert.True(r[0].Pleine);
        Assert.Equal("30 / 60", r[1].Texte);
    }

    [Fact]
    public void La_prochaine_echeance_est_la_plus_proche_de_l_annee_affichee()
    {
        var annee = Guid.NewGuid();
        var periodes = new List<PeriodeNotationApiDto>
        {
            new(Guid.NewGuid(), annee, "Trimestre 1", new(2026, 9, 1), new(2026, 12, 9), false, true),
            new(Guid.NewGuid(), annee, "Trimestre 2", new(2027, 1, 5), new(2027, 3, 30), false, false),
            new(Guid.NewGuid(), Guid.NewGuid(), "Autre", new(2026, 12, 5), new(2026, 12, 6), false, false),
        };

        Assert.Equal("Fin du Trimestre 1 dans 5 jours", TableauDeBordViewModel.TexteProchainEvenement(periodes, annee, new DateTime(2026, 12, 4)));
        Assert.Null(TableauDeBordViewModel.TexteProchainEvenement(periodes, annee, new DateTime(2027, 4, 1)));
    }

    [Fact]
    public void La_synchronisation_est_signalee_si_le_serveur_n_a_pas_ete_joint_depuis_plus_d_une_heure()
    {
        var maintenant = new DateTime(2026, 12, 4, 12, 0, 0, DateTimeKind.Utc);
        Assert.Equal((true, "Tout est envoyé"), TableauDeBordViewModel.EtatSynchro(true, maintenant.AddMinutes(-10), maintenant));
        var (aJour, texte) = TableauDeBordViewModel.EtatSynchro(false, maintenant.AddHours(-3), maintenant);
        Assert.False(aJour);
        Assert.Contains("envoi en attente", texte);
        Assert.Equal((false, "Pas encore synchronisé avec le serveur"), TableauDeBordViewModel.EtatSynchro(false, null, maintenant));
    }
}
