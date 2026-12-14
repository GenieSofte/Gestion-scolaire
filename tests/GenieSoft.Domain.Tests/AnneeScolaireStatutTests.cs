using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Regles;
using Xunit;

namespace GenieSoft.Domain.Tests;

/// <summary>RAPPORT §218 : le statut d'une année se calcule à partir des dates et de la date du jour.</summary>
public class AnneeScolaireStatutTests
{
    private static readonly AnneeDatee A2526 = new(Guid.NewGuid(), new DateTime(2025, 10, 1), new DateTime(2026, 6, 13));
    private static readonly AnneeDatee A2627 = new(Guid.NewGuid(), new DateTime(2026, 10, 1), new DateTime(2027, 6, 13));
    private static readonly AnneeDatee A2728 = new(Guid.NewGuid(), new DateTime(2027, 10, 1), new DateTime(2028, 6, 12));

    private static StatutAnneeScolaire Statut(AnneeDatee annee, DateTime jour, params AnneeDatee[] toutes) =>
        ReglesStatutAnnee.Calculer(annee.Id, toutes, jour);

    [Fact]
    public void Pendant_l_annee_elle_est_en_cours_la_precedente_cloturee_la_suivante_en_preparation()
    {
        var jour = new DateTime(2026, 12, 14);
        Assert.Equal(StatutAnneeScolaire.Cloturee, Statut(A2526, jour, A2526, A2627, A2728));
        Assert.Equal(StatutAnneeScolaire.EnCours, Statut(A2627, jour, A2526, A2627, A2728));
        Assert.Equal(StatutAnneeScolaire.EnPreparation, Statut(A2728, jour, A2526, A2627, A2728));
    }

    [Fact]
    public void Le_dernier_jour_l_annee_est_encore_en_cours_le_lendemain_la_suivante_prend_le_relais_meme_en_vacances()
    {
        Assert.Equal(StatutAnneeScolaire.EnCours, Statut(A2627, new DateTime(2027, 6, 13), A2627, A2728));

        var lendemain = new DateTime(2027, 6, 14);
        Assert.Equal(StatutAnneeScolaire.Cloturee, Statut(A2627, lendemain, A2627, A2728));
        Assert.Equal(StatutAnneeScolaire.EnCours, Statut(A2728, lendemain, A2627, A2728));
    }

    [Fact]
    public void Sans_annee_preparee_la_derniere_reste_en_cours_apres_sa_fin() =>
        Assert.Equal(StatutAnneeScolaire.EnCours, Statut(A2627, new DateTime(2027, 8, 1), A2526, A2627));

    [Fact]
    public void Une_annee_passee_creee_aujourd_hui_est_tout_de_suite_cloturee()
    {
        var passee = new AnneeDatee(Guid.NewGuid(), new DateTime(2024, 10, 1), new DateTime(2025, 6, 15));
        Assert.Equal(StatutAnneeScolaire.Cloturee, Statut(passee, new DateTime(2026, 12, 14), passee, A2627));
    }

    [Fact]
    public void Une_annee_rouverte_est_de_nouveau_modifiable()
    {
        var rouverte = A2526 with { Rouverte = true };
        Assert.Equal(StatutAnneeScolaire.EnCours, Statut(rouverte, new DateTime(2026, 12, 14), rouverte, A2627));
    }

    [Fact]
    public void La_reouverture_exige_un_motif_et_une_annee_cloturee_et_se_referme()
    {
        var a = new AnneeScolaire(Guid.NewGuid(), "2025-2026", A2526.DateDebut, A2526.DateFin);

        Assert.Throws<DomainException>(() => a.Rouvrir("  ", StatutAnneeScolaire.Cloturee, DateTime.UtcNow));
        Assert.Throws<DomainException>(() => a.Rouvrir("Erreur de note", StatutAnneeScolaire.EnCours, DateTime.UtcNow));
        Assert.Throws<DomainException>(() => a.Refermer(DateTime.UtcNow));

        a.Rouvrir("Erreur de note au 3e trimestre", StatutAnneeScolaire.Cloturee, DateTime.UtcNow);
        Assert.NotNull(a.RouverteLe);
        a.Refermer(DateTime.UtcNow);
        Assert.Null(a.RouverteLe);
    }

    [Fact]
    public void Une_annee_cloturee_ne_se_modifie_plus()
    {
        var a = new AnneeScolaire(Guid.NewGuid(), "2025-2026", A2526.DateDebut, A2526.DateFin);
        var ex = Assert.Throws<DomainException>(() => a.Modifier("X", a.DateDebut, a.DateFin, DateTime.UtcNow, StatutAnneeScolaire.Cloturee));
        Assert.Equal(AnneeScolaire.MessageAnneeCloturee, ex.Message);
    }

    private static AnneeExistante[] EnCoursEtPreparee() =>
    [
        new(A2627.Id, "2026-2027", A2627.DateDebut, A2627.DateFin),
        new(A2728.Id, "2027-2028", A2728.DateDebut, A2728.DateFin),
    ];

    [Fact]
    public void Une_seule_annee_en_preparation_a_la_fois_avec_la_date_ou_preparer_la_suivante()
    {
        var resultat = ReglesAnneeScolaire.Valider("2028-2029", new DateTime(2028, 10, 1), new DateTime(2029, 6, 15), EnCoursEtPreparee(),
            aujourdHui: new DateTime(2026, 12, 14));

        Assert.Equal("L'année 2027-2028 est déjà en préparation : une seule année se prépare à la fois. "
            + "Vous pourrez préparer la suivante à partir du 14/06/2027.", resultat.Erreur(ReglesAnneeScolaire.ChampDateDebut));
    }

    [Fact]
    public void Quand_la_preparee_devient_en_cours_on_peut_preparer_la_suivante() =>
        Assert.Empty(ReglesAnneeScolaire.Valider("2028-2029", new DateTime(2028, 10, 1), new DateTime(2029, 6, 15), EnCoursEtPreparee(),
            aujourdHui: new DateTime(2027, 6, 14)).Erreurs);

    [Fact]
    public void Une_annee_passee_se_cree_meme_si_une_annee_est_en_preparation() =>
        Assert.Empty(ReglesAnneeScolaire.Valider("2024-2025", new DateTime(2024, 10, 1), new DateTime(2025, 6, 15), EnCoursEtPreparee(),
            aujourdHui: new DateTime(2026, 12, 14)).Erreurs);
}
