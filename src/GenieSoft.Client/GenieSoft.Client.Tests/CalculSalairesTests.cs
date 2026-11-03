using System;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Finances;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Onglet Salaires de Finances (spec 2026-11-03) : prévu, payé, reste et état d'un mois.</summary>
public class CalculSalairesTests
{
    private static readonly DateTime Novembre = new(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly EnseignantSalaire Amadou = new(Guid.NewGuid(), "Amadou Ibrahim", true);

    private static DepenseApiDto Salaire(Guid enseignantId, decimal montant, DateTime mois, bool annulee = false) =>
        new(Guid.NewGuid(), CategorieDepense.IdSalairesEnseignants, Guid.NewGuid(), montant, mois.AddDays(4), "x", null, null, null, null,
            annulee, null, enseignantId, mois, null);

    private static RemunerationApiDto Mensuel(Guid enseignantId, decimal montant) => new(enseignantId, ModeRemuneration.Mensuel, montant);

    [Fact]
    public void Mois_donne_le_premier_jour_du_mois_en_UTC()
    {
        var mois = CalculSalaires.Mois(new DateTime(2026, 11, 17, 15, 30, 0, DateTimeKind.Local));

        Assert.Equal(Novembre, mois);
        Assert.Equal(DateTimeKind.Utc, mois.Kind);
    }

    [Fact]
    public void Un_mensuel_partiellement_paye_affiche_le_reste()
    {
        var ligne = Assert.Single(CalculSalaires.Lignes(Novembre, [Amadou], [Mensuel(Amadou.Id, 150_000m)], [Salaire(Amadou.Id, 100_000m, Novembre)]));

        Assert.Equal(100_000m, ligne.Paye);
        Assert.Equal(50_000m, ligne.Reste);
        Assert.Equal(EtatSalaire.Partiel, ligne.Etat);
    }

    [Fact]
    public void Un_mensuel_entierement_paye_est_paye()
    {
        var ligne = Assert.Single(CalculSalaires.Lignes(Novembre, [Amadou], [Mensuel(Amadou.Id, 150_000m)],
            [Salaire(Amadou.Id, 100_000m, Novembre), Salaire(Amadou.Id, 50_000m, Novembre)]));

        Assert.Equal(0m, ligne.Reste);
        Assert.Equal(EtatSalaire.Paye, ligne.Etat);
    }

    [Fact]
    public void Un_paiement_annule_d_un_autre_mois_ou_d_une_autre_categorie_ne_compte_pas()
    {
        var autreCategorie = Salaire(Amadou.Id, 150_000m, Novembre) with { CategorieDepenseId = Guid.NewGuid() };

        var ligne = Assert.Single(CalculSalaires.Lignes(Novembre, [Amadou], [Mensuel(Amadou.Id, 150_000m)],
            [Salaire(Amadou.Id, 150_000m, Novembre, annulee: true), Salaire(Amadou.Id, 150_000m, Novembre.AddMonths(-1)), autreCategorie]));

        Assert.Equal(0m, ligne.Paye);
        Assert.Equal(EtatSalaire.NonPaye, ligne.Etat);
    }

    [Fact]
    public void Deux_paiements_complets_donnent_trop_paye()
    {
        var ligne = Assert.Single(CalculSalaires.Lignes(Novembre, [Amadou], [Mensuel(Amadou.Id, 150_000m)],
            [Salaire(Amadou.Id, 150_000m, Novembre), Salaire(Amadou.Id, 150_000m, Novembre)]));

        Assert.Equal(-150_000m, ligne.Reste);
        Assert.Equal(EtatSalaire.TropPaye, ligne.Etat);
    }

    [Fact]
    public void Un_horaire_n_a_pas_de_reste()
    {
        var ligne = Assert.Single(CalculSalaires.Lignes(Novembre, [Amadou],
            [new RemunerationApiDto(Amadou.Id, ModeRemuneration.Horaire, 2_000m)], [Salaire(Amadou.Id, 24_000m, Novembre)]));

        Assert.Null(ligne.Reste);
        Assert.Equal(EtatSalaire.Paye, ligne.Etat);
    }

    [Fact]
    public void Un_horaire_sans_paiement_n_est_pas_paye() =>
        Assert.Equal(EtatSalaire.NonPaye, Assert.Single(CalculSalaires.Lignes(Novembre, [Amadou],
            [new RemunerationApiDto(Amadou.Id, ModeRemuneration.Horaire, 2_000m)], [])).Etat);

    [Fact]
    public void Un_enseignant_sans_salaire_prevu_est_signale() =>
        Assert.Equal(EtatSalaire.SansSalairePrevu, Assert.Single(CalculSalaires.Lignes(Novembre, [Amadou], [], [])).Etat);

    [Fact]
    public void Un_archive_n_apparait_que_s_il_a_ete_paye_ce_mois()
    {
        var archive = new EnseignantSalaire(Guid.NewGuid(), "Zeinabou Moussa", false);

        Assert.Empty(CalculSalaires.Lignes(Novembre, [archive], [], []));
        Assert.Single(CalculSalaires.Lignes(Novembre, [archive], [], [Salaire(archive.Id, 10_000m, Novembre)]));
    }

    [Fact]
    public void Les_lignes_sont_triees_par_nom()
    {
        var zeinabou = new EnseignantSalaire(Guid.NewGuid(), "Zeinabou Moussa", true);

        var lignes = CalculSalaires.Lignes(Novembre, [zeinabou, Amadou], [], []);

        Assert.Equal(["Amadou Ibrahim", "Zeinabou Moussa"], [lignes[0].Nom, lignes[1].Nom]);
    }

    [Theory]
    [InlineData(ModeRemuneration.Mensuel, 150000, 100000, null, 50000.0)]
    [InlineData(ModeRemuneration.Mensuel, 150000, 150000, null, null)]
    [InlineData(ModeRemuneration.Mensuel, 150000, 200000, null, null)]
    [InlineData(ModeRemuneration.Horaire, 2000, 0, 12.5, 25000.0)]
    [InlineData(ModeRemuneration.Horaire, 2000, 0, null, null)]
    public void Le_montant_propose_suit_le_mode(ModeRemuneration mode, double montant, double dejaPaye, double? heures, double? attendu) =>
        Assert.Equal((decimal?)attendu, CalculSalaires.MontantPropose(
            new RemunerationApiDto(Guid.NewGuid(), mode, (decimal)montant), (decimal)dejaPaye, (decimal?)heures));

    [Fact]
    public void Sans_salaire_prevu_aucun_montant_n_est_propose() =>
        Assert.Null(CalculSalaires.MontantPropose(null, 0m, 10m));
}
