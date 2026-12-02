using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Tests.Entities;

public class EcheancierTests
{
    [Fact]
    public void Constructeur_cree_un_echeancier_actif_avec_solde_egal_au_montant_total()
    {
        var etablissementId = Guid.NewGuid();
        var eleveId = Guid.NewGuid();
        var typeFraisId = Guid.NewGuid();
        var periodeFraisId = Guid.NewGuid();
        var echeance = new DateTime(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc);

        var echeancier = new Echeancier(etablissementId, eleveId, typeFraisId, periodeFraisId, Guid.Parse("20262027-0000-0000-0000-000000000001"), 50000m, echeance);

        Assert.NotEqual(Guid.Empty, echeancier.Id);
        Assert.Equal(eleveId, echeancier.EleveId);
        Assert.Equal(typeFraisId, echeancier.TypeFraisId);
        Assert.Equal(periodeFraisId, echeancier.PeriodeFraisId);
        Assert.Equal(50000m, echeancier.MontantTotal);
        Assert.Equal(0m, echeancier.MontantPaye);
        Assert.Equal(50000m, echeancier.Solde);
        Assert.Equal(StatutEcheancier.Actif, echeancier.Statut);
    }

    [Fact]
    public void Constructeur_accepte_echeance_nulle()
    {
        var echeancier = new Echeancier(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.Parse("20262027-0000-0000-0000-000000000001"), 10000m, null);
        Assert.Null(echeancier.Echeance);
    }

    [Fact]
    public void Constructeur_refuse_eleve_vide()
    {
        Assert.Throws<DomainException>(() => new Echeancier(Guid.NewGuid(), Guid.Empty, Guid.NewGuid(), Guid.NewGuid(), Guid.Parse("20262027-0000-0000-0000-000000000001"), 10000m, null));
    }

    [Fact]
    public void Constructeur_refuse_montant_total_negatif_ou_nul()
    {
        Assert.Throws<DomainException>(() => new Echeancier(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.Parse("20262027-0000-0000-0000-000000000001"), 0m, null));
        Assert.Throws<DomainException>(() => new Echeancier(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.Parse("20262027-0000-0000-0000-000000000001"), -100m, null));
    }

    [Fact]
    public void AppliquerPaiement_diminue_le_solde_et_reste_actif_si_partiel()
    {
        var echeancier = new Echeancier(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.Parse("20262027-0000-0000-0000-000000000001"), 50000m, null);

        echeancier.AppliquerPaiement(20000m, DateTime.UtcNow);

        Assert.Equal(20000m, echeancier.MontantPaye);
        Assert.Equal(30000m, echeancier.Solde);
        Assert.Equal(StatutEcheancier.Actif, echeancier.Statut);
    }

    [Fact]
    public void AppliquerPaiement_passe_au_statut_Solde_quand_le_solde_atteint_zero()
    {
        var echeancier = new Echeancier(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.Parse("20262027-0000-0000-0000-000000000001"), 50000m, null);

        echeancier.AppliquerPaiement(50000m, DateTime.UtcNow);

        Assert.Equal(0m, echeancier.Solde);
        Assert.Equal(StatutEcheancier.Solde, echeancier.Statut);
    }

    [Fact]
    public void AppliquerPaiement_refuse_un_montant_superieur_au_solde_et_ne_mute_rien()
    {
        var echeancier = new Echeancier(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.Parse("20262027-0000-0000-0000-000000000001"), 50000m, null);

        Assert.Throws<DomainException>(() => echeancier.AppliquerPaiement(50001m, DateTime.UtcNow));
        Assert.Equal(0m, echeancier.MontantPaye);
        Assert.Equal(50000m, echeancier.Solde);
        Assert.Equal(StatutEcheancier.Actif, echeancier.Statut);
    }

    [Fact]
    public void AppliquerPaiement_refuse_montant_negatif_ou_nul()
    {
        var echeancier = new Echeancier(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.Parse("20262027-0000-0000-0000-000000000001"), 50000m, null);
        Assert.Throws<DomainException>(() => echeancier.AppliquerPaiement(0m, DateTime.UtcNow));
        Assert.Throws<DomainException>(() => echeancier.AppliquerPaiement(-10m, DateTime.UtcNow));
    }

    [Fact]
    public void RetirerPaiement_reintegre_le_montant_et_repasse_actif()
    {
        var echeancier = new Echeancier(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.Parse("20262027-0000-0000-0000-000000000001"), 50000m, null);
        echeancier.AppliquerPaiement(50000m, DateTime.UtcNow);

        echeancier.RetirerPaiement(50000m, DateTime.UtcNow);

        Assert.Equal(0m, echeancier.MontantPaye);
        Assert.Equal(50000m, echeancier.Solde);
        Assert.Equal(StatutEcheancier.Actif, echeancier.Statut);
    }

    [Fact]
    public void RetirerPaiement_partiel_laisse_un_solde_actif()
    {
        var echeancier = new Echeancier(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.Parse("20262027-0000-0000-0000-000000000001"), 50000m, null);
        echeancier.AppliquerPaiement(30000m, DateTime.UtcNow);

        echeancier.RetirerPaiement(10000m, DateTime.UtcNow);

        Assert.Equal(20000m, echeancier.MontantPaye);
        Assert.Equal(30000m, echeancier.Solde);
        Assert.Equal(StatutEcheancier.Actif, echeancier.Statut);
    }

    [Fact]
    public void Constructeur_refuse_un_montant_total_trop_grand()
    {
        Assert.Throws<DomainException>(() => new Echeancier(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.Parse("20262027-0000-0000-0000-000000000001"), 10_000_000_000m, null));
    }

    [Fact]
    public void Constructeur_accepte_un_montant_total_de_exactement_9_999_999_999()
    {
        var echeancier = new Echeancier(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.Parse("20262027-0000-0000-0000-000000000001"), 9_999_999_999m, null);
        Assert.Equal(9_999_999_999m, echeancier.MontantTotal);
    }

    [Fact]
    public void Constructeur_applique_la_reduction_au_solde_initial_et_trim_le_motif()
    {
        var echeancier = new Echeancier(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.Parse("20262027-0000-0000-0000-000000000001"), 50000m, null, 10000m, "  Bourse au mérite  ");

        Assert.Equal(50000m, echeancier.MontantTotal);
        Assert.Equal(10000m, echeancier.MontantReduction);
        Assert.Equal("Bourse au mérite", echeancier.MotifReduction);
        Assert.Equal(40000m, echeancier.Solde);
        Assert.Equal(StatutEcheancier.Actif, echeancier.Statut);
    }

    [Fact]
    public void Constructeur_refuse_une_reduction_sans_motif()
    {
        Assert.Throws<DomainException>(() => new Echeancier(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.Parse("20262027-0000-0000-0000-000000000001"), 50000m, null, 10000m, null));
        Assert.Throws<DomainException>(() => new Echeancier(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.Parse("20262027-0000-0000-0000-000000000001"), 50000m, null, 10000m, "   "));
    }

    [Fact]
    public void Constructeur_refuse_une_reduction_negative_ou_superieure_au_montant_total()
    {
        Assert.Throws<DomainException>(() => new Echeancier(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.Parse("20262027-0000-0000-0000-000000000001"), 50000m, null, -1m, "Motif"));
        Assert.Throws<DomainException>(() => new Echeancier(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.Parse("20262027-0000-0000-0000-000000000001"), 50000m, null, 50001m, "Motif"));
    }

    [Fact]
    public void Constructeur_avec_reduction_egale_au_montant_total_passe_directement_au_statut_Solde()
    {
        var echeancier = new Echeancier(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.Parse("20262027-0000-0000-0000-000000000001"), 50000m, null, 50000m, "Bourse complète");

        Assert.Equal(0m, echeancier.Solde);
        Assert.Equal(StatutEcheancier.Solde, echeancier.Statut);
    }

    [Fact]
    public void RetirerPaiement_recalcule_le_solde_net_de_la_reduction()
    {
        var echeancier = new Echeancier(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.Parse("20262027-0000-0000-0000-000000000001"), 50000m, null, 10000m, "Bourse");
        echeancier.AppliquerPaiement(40000m, DateTime.UtcNow);

        echeancier.RetirerPaiement(15000m, DateTime.UtcNow);

        Assert.Equal(25000m, echeancier.MontantPaye);
        Assert.Equal(15000m, echeancier.Solde);
        Assert.Equal(StatutEcheancier.Actif, echeancier.Statut);
    }

    /// <summary>Bug réel signalé le 2026-10-12 : la seule façon de corriger un échéancier mal
    /// saisi était d'en créer un second, dépassant silencieusement le tarif de la grille pour
    /// cette période (désormais refusé par CreerEcheancierHandler/ServiceEcheanciersLocal) —
    /// "normalement il faut qu'on puisse modifier l'échéancier si un paiement n'a pas été
    /// effectué même une seule fois" (demande explicite de l'utilisateur).</summary>
    [Fact]
    public void Modifier_change_le_montant_et_recalcule_le_solde_dun_echeancier_jamais_paye()
    {
        var echeancier = new Echeancier(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.Parse("20262027-0000-0000-0000-000000000001"), 50000m, null);
        var nouvelleEcheance = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);

        echeancier.Modifier(70000m, nouvelleEcheance, 0m, null, DateTime.UtcNow);

        Assert.Equal(70000m, echeancier.MontantTotal);
        Assert.Equal(nouvelleEcheance, echeancier.Echeance);
        Assert.Equal(70000m, echeancier.Solde);
        Assert.Equal(StatutEcheancier.Actif, echeancier.Statut);
    }

    [Fact]
    public void Modifier_refuse_dechanger_quoi_que_ce_soit_des_quun_paiement_meme_partiel_a_ete_enregistre()
    {
        var echeancier = new Echeancier(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.Parse("20262027-0000-0000-0000-000000000001"), 50000m, null);
        echeancier.AppliquerPaiement(1m, DateTime.UtcNow);

        Assert.Throws<DomainException>(() => echeancier.Modifier(60000m, null, 0m, null, DateTime.UtcNow));
        Assert.Equal(50000m, echeancier.MontantTotal);
    }

    [Fact]
    public void Modifier_applique_la_reduction_au_nouveau_solde_et_trim_le_motif()
    {
        var echeancier = new Echeancier(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.Parse("20262027-0000-0000-0000-000000000001"), 50000m, null);

        echeancier.Modifier(50000m, null, 10000m, "  Bourse au mérite  ", DateTime.UtcNow);

        Assert.Equal(10000m, echeancier.MontantReduction);
        Assert.Equal("Bourse au mérite", echeancier.MotifReduction);
        Assert.Equal(40000m, echeancier.Solde);
    }

    [Fact]
    public void Modifier_refuse_les_memes_bornes_que_le_constructeur()
    {
        var echeancier = new Echeancier(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.Parse("20262027-0000-0000-0000-000000000001"), 50000m, null);

        Assert.Throws<DomainException>(() => echeancier.Modifier(0m, null, 0m, null, DateTime.UtcNow));
        Assert.Throws<DomainException>(() => echeancier.Modifier(10_000_000_000m, null, 0m, null, DateTime.UtcNow));
        Assert.Throws<DomainException>(() => echeancier.Modifier(50000m, null, 10000m, null, DateTime.UtcNow));
        Assert.Throws<DomainException>(() => echeancier.Modifier(50000m, null, 50001m, "Motif", DateTime.UtcNow));
    }

    // ---- RAPPORT.md §153 : année scolaire et doublons par année ----

    private static readonly Guid Eleve = Guid.NewGuid(), Type = Guid.NewGuid(), T1 = Guid.NewGuid(), T2 = Guid.NewGuid();
    private static readonly Guid Annee1 = Guid.NewGuid(), Annee2 = Guid.NewGuid();

    private static Echeancier Ech(Guid periode, Guid annee) => new(Guid.NewGuid(), Eleve, Type, periode, annee, 1000m, null);

    [Fact]
    public void Constructeur_exige_l_annee_scolaire()
    {
        Assert.Throws<DomainException>(() => new Echeancier(Guid.NewGuid(), Eleve, Type, T1, Guid.Empty, 1000m, null));
        Assert.Equal(Annee1, Ech(T1, Annee1).AnneeScolaireId);
    }

    [Fact]
    public void Doublon_par_periode_refuse_meme_annee_accepte_annee_suivante()
    {
        var existants = new[] { Ech(T1, Annee1) };
        Assert.NotNull(Echeancier.MotifDoublon(existants, Eleve, Type, T1, Annee1, typeAnnuel: false));
        Assert.Null(Echeancier.MotifDoublon(existants, Eleve, Type, T1, Annee2, typeAnnuel: false));
        Assert.Null(Echeancier.MotifDoublon(existants, Eleve, Type, T2, Annee1, typeAnnuel: false));
    }

    [Fact]
    public void Doublon_annuel_refuse_meme_annee_toute_periode_accepte_annee_suivante()
    {
        var existants = new[] { Ech(T1, Annee1) };
        Assert.NotNull(Echeancier.MotifDoublon(existants, Eleve, Type, T2, Annee1, typeAnnuel: true));
        Assert.Null(Echeancier.MotifDoublon(existants, Eleve, Type, T1, Annee2, typeAnnuel: true));
    }

    [Fact]
    public void Doublon_ignore_l_echeancier_lui_meme()
    {
        var existant = Ech(T1, Annee1);
        Assert.Null(Echeancier.MotifDoublon([existant], Eleve, Type, T1, Annee1, typeAnnuel: true, ignorerId: existant.Id));
    }

    [Fact]
    public void Identifiant_tire_de_la_cle_est_le_meme_sur_deux_postes_et_change_avec_la_cle()
    {
        var ecole = Guid.NewGuid();
        var a = new Echeancier(ecole, Eleve, Type, T1, Annee1, 1000m, null);
        var b = new Echeancier(ecole, Eleve, Type, T1, Annee1, 1000m, null);
        Assert.Equal(a.Id, b.Id);
        Assert.NotEqual(a.Id, new Echeancier(ecole, Eleve, Type, T2, Annee1, 1000m, null).Id);
        Assert.NotEqual(a.Id, new Echeancier(ecole, Eleve, Type, T1, Annee2, 1000m, null).Id);
        Assert.NotEqual(a.Id, new Echeancier(Guid.NewGuid(), Eleve, Type, T1, Annee1, 1000m, null).Id);
    }

    [Fact]
    public void Identifiant_d_un_frais_annuel_ignore_la_periode()
    {
        var ecole = Guid.NewGuid();
        Assert.Equal(Echeancier.IdentifiantPour(ecole, Eleve, Type, T1, Annee1, typeAnnuel: true),
                     Echeancier.IdentifiantPour(ecole, Eleve, Type, T2, Annee1, typeAnnuel: true));
        Assert.NotEqual(Echeancier.IdentifiantPour(ecole, Eleve, Type, T1, Annee1), Echeancier.IdentifiantPour(ecole, Eleve, Type, T2, Annee1));
    }

    [Fact]
    public void Identifiant_libre_evite_celui_d_une_ligne_archivee()
    {
        var ecole = Guid.NewGuid();
        var archivee = new Echeancier(ecole, Eleve, Type, T1, Annee1, 1000m, null);
        Assert.NotEqual(archivee.Id, Echeancier.IdentifiantLibre([archivee], ecole, Eleve, Type, T1, Annee1, typeAnnuel: false));
        Assert.Equal(archivee.Id, Echeancier.IdentifiantLibre([], ecole, Eleve, Type, T1, Annee1, typeAnnuel: false));
    }

    [Fact]
    public void Recalcul_prend_la_somme_des_paiements_comme_verite()
    {
        var e = new Echeancier(Guid.NewGuid(), Eleve, Type, T1, Annee1, 100_000m, null, 10_000m, "Bourse");
        e.AppliquerPaiement(20_000m, DateTime.UtcNow); // ce poste ne voit que son encaissement

        e.RecalculerPaiements(40_000m, DateTime.UtcNow); // le serveur voit aussi celui de l'autre poste
        Assert.Equal(40_000m, e.MontantPaye);
        Assert.Equal(50_000m, e.Solde);
        Assert.Equal(StatutEcheancier.Actif, e.Statut);

        e.RecalculerPaiements(95_000m, DateTime.UtcNow); // trop-perçu : solde à 0, le payé reste visible
        Assert.Equal(0m, e.Solde);
        Assert.Equal(95_000m, e.MontantPaye);
        Assert.Equal(StatutEcheancier.Solde, e.Statut);
        Assert.Throws<DomainException>(() => e.RecalculerPaiements(-1m, DateTime.UtcNow));
    }
}
