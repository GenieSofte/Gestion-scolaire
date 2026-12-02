using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Regles;

namespace GenieSoft.Domain.Tests.Entities;

/// <summary>Finances, Travail 1b à 1d : états, réduction, crédit, échéance par période, retard.</summary>
public class EcheancierEtatsTests
{
    private static readonly DateTime Maintenant = new(2026, 12, 2, 10, 0, 0, DateTimeKind.Utc);

    private static Echeancier Frais(decimal total = 100_000m) =>
        new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), total, null);

    [Fact]
    public void Annuler_un_frais_paye_rend_le_paye_en_credit()
    {
        var e = Frais();
        e.RecalculerPaiements(40_000m, Maintenant);
        e.Annuler("Départ de l'élève", Guid.NewGuid(), Maintenant);
        Assert.Equal(EtatEcheancier.Annule, e.Etat);
        Assert.Equal(0m, e.NetDu);
        Assert.Equal(0m, e.Solde);
        Assert.Equal(40_000m, e.Credit);
    }

    [Fact]
    public void Annuler_sans_motif_est_refuse()
    {
        var e = Frais();
        Assert.Throws<DomainException>(() => e.Annuler("  ", null, Maintenant));
    }

    [Fact]
    public void Un_frais_exonere_refuse_paiement_reduction_et_annulation()
    {
        var e = Frais();
        e.Exonerer("Enfant du personnel", null, Maintenant);
        Assert.Throws<DomainException>(() => e.AppliquerPaiement(1_000m, Maintenant));
        Assert.Throws<DomainException>(() => e.AccorderReduction(1_000m, null, "Bourse", Maintenant));
        Assert.Throws<DomainException>(() => e.Annuler("x", null, Maintenant));
    }

    [Fact]
    public void Retablir_remet_le_frais_du()
    {
        var e = Frais();
        e.Annuler("Erreur", null, Maintenant);
        e.Retablir("Erreur corrigée", null, Maintenant);
        Assert.Equal(EtatEcheancier.Actif, e.Etat);
        Assert.Equal(100_000m, e.Solde);
        Assert.Throws<DomainException>(() => e.Retablir("encore", null, Maintenant));
    }

    [Fact]
    public void Reduction_apres_paiement_cree_un_credit()
    {
        var e = Frais();
        e.RecalculerPaiements(90_000m, Maintenant);
        e.AccorderReduction(20_000m, null, "Bourse", Maintenant);
        Assert.Equal(0m, e.Solde);
        Assert.Equal(StatutEcheancier.Solde, e.Statut);
        Assert.Equal(10_000m, e.Credit);
    }

    [Fact]
    public void Reduction_refuse_centimes_depassement_et_absence_de_motif()
    {
        var e = Frais();
        Assert.Throws<DomainException>(() => e.AccorderReduction(10.5m, null, "Bourse", Maintenant));
        Assert.Throws<DomainException>(() => e.AccorderReduction(100_001m, null, "Bourse", Maintenant));
        Assert.Throws<DomainException>(() => e.AccorderReduction(1_000m, null, null, Maintenant));
    }

    [Fact]
    public void Reduction_a_zero_efface_motif_et_pourcentage()
    {
        var e = Frais();
        e.AccorderReduction(10_000m, 10m, "Fratrie", Maintenant);
        e.AccorderReduction(0m, 10m, null, Maintenant);
        Assert.Null(e.MotifReduction);
        Assert.Null(e.PourcentageReduction);
        Assert.Equal(100_000m, e.Solde);
    }

    [Theory]
    [InlineData(33_333, 10, 3_333)]
    [InlineData(25_005, 10, 2_501)]
    [InlineData(100_000, 100, 100_000)]
    public void Pourcentage_converti_en_fcfa_entiers(decimal total, decimal pct, decimal attendu) =>
        Assert.Equal(attendu, Echeancier.ReductionDepuisPourcentage(total, pct));

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public void Pourcentage_hors_bornes_refuse(decimal pct) =>
        Assert.Throws<DomainException>(() => Echeancier.ReductionDepuisPourcentage(100_000m, pct));

    [Fact]
    public void Montant_avec_centimes_refuse_a_la_creation() =>
        Assert.Throws<DomainException>(() => Frais(100_000.50m));

    [Fact]
    public void Credit_eleve_somme_les_frais_moins_le_rembourse()
    {
        var a = Frais();
        a.RecalculerPaiements(110_000m, Maintenant);
        var b = Frais();
        b.RecalculerPaiements(30_000m, Maintenant);
        b.Annuler("Erreur", null, Maintenant);
        Assert.Equal(35_000m, CreditEleve.Disponible([a, b], 5_000m));
    }

    [Fact]
    public void VerifierRegles_refuse_une_annulation_poussee_sans_motif()
    {
        var e = Frais();
        e.Annuler("ok", null, Maintenant);
        typeof(Echeancier).GetProperty(nameof(Echeancier.MotifEtat))!.SetValue(e, null);
        Assert.Throws<DomainException>(() => Echeancier.VerifierRegles(e));
    }

    [Theory]
    [InlineData(1_000, "2026-12-01", "2026-12-02", true)]
    [InlineData(1_000, "2026-12-02", "2026-12-02", false)]
    [InlineData(0, "2026-11-01", "2026-12-02", false)]
    [InlineData(1_000, null, "2026-12-02", false)]
    public void Retard_compare_les_dates_seules(decimal reste, string? limite, string aujourdhui, bool attendu) =>
        Assert.Equal(attendu, SituationPaiement.EstEnRetard(reste,
            limite is null ? null : DateTime.Parse(limite).AddHours(23), DateTime.Parse(aujourdhui).AddHours(8)));

    [Fact]
    public void Echeance_de_frais_hors_annee_refusee_et_identifiant_stable()
    {
        var annee = new AnneeScolaire(Guid.NewGuid(), "2026-2027", new DateTime(2026, 9, 1), new DateTime(2027, 7, 31));
        var type = Guid.NewGuid();
        var periode = Guid.NewGuid();
        Assert.Throws<DomainException>(() => new EcheanceFrais(annee.EtablissementId, type, periode, annee, new DateTime(2027, 9, 1)));
        var e1 = new EcheanceFrais(annee.EtablissementId, type, periode, annee, new DateTime(2026, 10, 15));
        Assert.Equal(EcheanceFrais.IdentifiantPour(annee.EtablissementId, type, periode, annee.Id), e1.Id);
    }

    [Fact]
    public void Remboursement_refuse_montant_nul_et_motif_vide()
    {
        Assert.Throws<DomainException>(() =>
            new Remboursement(Guid.NewGuid(), Guid.NewGuid(), 0m, "Trop-perçu", Maintenant, Guid.NewGuid(), "RB-1", null));
        Assert.Throws<DomainException>(() =>
            new Remboursement(Guid.NewGuid(), Guid.NewGuid(), 5_000m, " ", Maintenant, Guid.NewGuid(), "RB-1", null));
    }

    /// <summary>Règle commune poste / serveur : chaque geste exige son droit, et seulement le sien.</summary>
    [Theory]
    [InlineData("reduire", "", false)]
    [InlineData("reduire", DroitsFrais.Reduire, true)]
    [InlineData("reduire", DroitsFrais.Annuler, false)]
    [InlineData("annuler", "", false)]
    [InlineData("annuler", DroitsFrais.Annuler, true)]
    [InlineData("annuler", DroitsFrais.Reduire, false)]
    [InlineData("echeance", "", true)]
    public void DroitsFrais_exige_le_droit_du_geste(string geste, string droit, bool permis)
    {
        var e = Frais();
        var avant = TermesFrais.De(e);
        switch (geste)
        {
            case "reduire": e.AccorderReduction(10_000m, null, "Bourse", Maintenant); break;
            case "annuler": e.Annuler("Départ", null, Maintenant); break;
            default: e.Modifier(e.MontantTotal, Maintenant.AddDays(30), 0m, null, Maintenant); break;
        }

        var verifier = () => DroitsFrais.Exiger(d => d == droit, e, avant);

        if (permis) verifier();
        else Assert.Contains("réservé", Assert.Throws<DomainException>(verifier).Message);
    }

    [Fact]
    public void DroitsFrais_une_creation_reduite_exige_frais_reduire()
    {
        var e = new Echeancier(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 100_000m, null, 5_000m, "Fratrie");
        Assert.Throws<DomainException>(() => DroitsFrais.Exiger(_ => false, e, avant: null));
        DroitsFrais.Exiger(d => d == DroitsFrais.Reduire, e, avant: null);
    }
}
