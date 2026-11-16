using GenieSoft.Domain.Regles;
using Xunit;

namespace GenieSoft.Domain.Tests.Regles;

/// <summary>Règles de Paramètres &gt; Frais de scolarité (RAPPORT.md §100, Phase 1) : types de frais, périodes, tarifs et montants en FCFA.</summary>
public class ReglesFraisTests
{
    private static TypeFraisExistant Type(string nom, bool systeme = false) => new(Guid.NewGuid(), nom, systeme);

    private static PeriodeFraisExistante Periode(string libelle, bool systeme = false) => new(Guid.NewGuid(), libelle, systeme);

    // ---------- Types de frais ----------

    [Fact]
    public void Un_nom_de_type_vide_est_refuse_avec_un_exemple()
    {
        Assert.Equal("Le nom du type de frais est obligatoire (ex. « Scolarité »).", ReglesTypeFrais.Valider("  ", []).Erreur("Nom"));
    }

    [Fact]
    public void Un_nom_de_type_d_un_seul_caractere_est_refuse()
    {
        Assert.Equal("Le nom du type de frais doit comporter au moins 2 caractères.", ReglesTypeFrais.Valider("A", []).Erreur("Nom"));
    }

    [Fact]
    public void Un_nom_de_type_de_61_caracteres_est_refuse_et_60_sont_acceptes()
    {
        Assert.Equal("Le nom du type de frais ne doit pas dépasser 60 caractères.", ReglesTypeFrais.Valider(new string('a', 61), []).Erreur("Nom"));
        Assert.True(ReglesTypeFrais.Valider(new string('a', 60), []).EstValide);
    }

    [Theory]
    [InlineData("<b>Cantine</b>")]
    [InlineData("Cantine!")]
    [InlineData("Cantine​")]
    public void Un_nom_de_type_avec_des_caracteres_non_autorises_est_refuse(string nom)
    {
        Assert.StartsWith("Le nom du type de frais contient des caractères non autorisés.", ReglesTypeFrais.Valider(nom, []).Erreur("Nom"));
    }

    [Fact]
    public void Un_nom_de_type_sans_lettre_ni_chiffre_est_refuse()
    {
        Assert.Equal("Le nom du type de frais doit contenir au moins une lettre ou un chiffre.", ReglesTypeFrais.Valider("- -", []).Erreur("Nom"));
    }

    [Theory]
    [InlineData("Assurance & santé (annuelle)")]
    [InlineData("Frais d'examen")]
    [InlineData("Tenue - sport")]
    [InlineData("Transport 2025/2026")]
    public void Des_noms_de_frais_reels_sont_acceptes(string nom)
    {
        Assert.True(ReglesTypeFrais.Valider(nom, []).EstValide);
    }

    [Fact]
    public void Deux_noms_qui_ne_different_que_par_la_casse_ou_les_accents_sont_un_doublon()
    {
        var existants = new[] { Type("Scolarité") };

        var resultat = ReglesTypeFrais.Valider("SCOLARITE", existants);

        Assert.Equal("Un type de frais équivalent existe déjà : « Scolarité ».", resultat.Erreur("Nom"));
    }

    [Fact]
    public void Un_type_fourni_par_GenieSoft_compte_dans_la_detection_des_doublons()
    {
        var existants = new[] { Type("Frais d'inscription", systeme: true) };

        Assert.False(ReglesTypeFrais.Valider("frais d inscription", existants).EstValide);
    }

    [Fact]
    public void Un_type_renomme_ne_se_compare_pas_a_lui_meme()
    {
        var courant = Type("Scolarite");

        var resultat = ReglesTypeFrais.Valider("Scolarité", [courant], ignorerId: courant.Id, creation: false);

        Assert.True(resultat.EstValide);
    }

    [Fact]
    public void Le_plafond_de_trente_types_s_applique_a_la_creation_mais_pas_au_renommage()
    {
        var existants = Enumerable.Range(1, 30).Select(i => Type($"Type {i}")).ToList();

        var creation = ReglesTypeFrais.Valider("Nouveau", existants);
        var renommage = ReglesTypeFrais.Valider("Renommé", existants, ignorerId: existants[0].Id, creation: false);

        Assert.Equal("Vous avez déjà 30 types de frais : c'est le maximum. Archivez ceux qui ne servent plus.", creation.Erreur("Nom"));
        Assert.True(renommage.EstValide);
    }

    // ---------- Périodes de frais ----------

    [Fact]
    public void Un_nom_de_periode_vide_est_refuse_avec_un_exemple()
    {
        Assert.Equal("Le nom de la période est obligatoire (ex. « Trimestre 1 »).", ReglesPeriodeFrais.Valider("", []).Erreur("Libelle"));
    }

    [Fact]
    public void Un_nom_de_periode_de_41_caracteres_est_refuse_et_40_sont_acceptes()
    {
        Assert.Equal("Le nom de la période ne doit pas dépasser 40 caractères.", ReglesPeriodeFrais.Valider(new string('a', 41), []).Erreur("Libelle"));
        Assert.True(ReglesPeriodeFrais.Valider(new string('a', 40), []).EstValide);
    }

    [Fact]
    public void Deux_periodes_equivalentes_sont_un_doublon()
    {
        var resultat = ReglesPeriodeFrais.Valider("trimestre1", [Periode("Trimestre 1")]);

        Assert.Equal("Une période équivalente existe déjà : « Trimestre 1 ».", resultat.Erreur("Libelle"));
    }

    [Fact]
    public void Le_plafond_de_douze_periodes_s_applique_a_la_creation()
    {
        var existantes = Enumerable.Range(1, 12).Select(i => Periode($"Période {i}")).ToList();

        Assert.Equal("Vous avez déjà 12 périodes : c'est le maximum. Archivez celles qui ne servent plus.",
            ReglesPeriodeFrais.Valider("Nouvelle", existantes).Erreur("Libelle"));
        Assert.True(ReglesPeriodeFrais.Valider("Renommée", existantes, ignorerId: existantes[0].Id, creation: false).EstValide);
    }

    [Fact]
    public void Le_code_d_une_periode_derive_du_libelle()
    {
        Assert.Equal("TRIMESTRE_1", ReglesPeriodeFrais.GenererCode("Trimestre 1", []));
        Assert.Equal("PERIODE_ETE", ReglesPeriodeFrais.GenererCode("Période été", []));
    }

    [Fact]
    public void Le_code_d_une_periode_reste_unique_face_aux_codes_deja_pris_casse_ignoree()
    {
        var pris = new[] { "TRIMESTRE_1", "trimestre_1_2" };

        Assert.Equal("TRIMESTRE_1_3", ReglesPeriodeFrais.GenererCode("Trimestre 1", pris));
    }

    [Fact]
    public void Un_libelle_sans_lettre_ni_chiffre_donne_un_code_par_defaut_et_un_long_libelle_reste_dans_la_colonne()
    {
        Assert.Equal("PERIODE", ReglesPeriodeFrais.GenererCode("---", []));

        var long_ = ReglesPeriodeFrais.GenererCode(new string('a', 120), [new string('A', 46)]);
        Assert.True(long_.Length <= ReglesPeriodeFrais.CodeLongueurMax);
    }

    // ---------- Montants en FCFA ----------

    [Fact]
    public void Un_montant_s_ecrit_avec_une_espace_insecable_entre_les_milliers()
    {
        Assert.Equal("45 000 FCFA", MontantsFcfa.Formater(45000m));
        Assert.Equal("1 234 567", MontantsFcfa.Nombre(1234567m));
        Assert.Equal("0", MontantsFcfa.Nombre(0m));
    }

    [Theory]
    [InlineData("45000", 45000)]
    [InlineData("45 000", 45000)]
    [InlineData("45 000", 45000)]
    [InlineData("45 000", 45000)]
    [InlineData("45 000 FCFA", 45000)]
    [InlineData("45000F", 45000)]
    [InlineData("45 000 f cfa", 45000)]
    [InlineData("45000 xof", 45000)]
    [InlineData("'45'000", 45000)]
    public void Une_saisie_en_chiffres_est_lue(string texte, int attendu)
    {
        Assert.True(MontantsFcfa.TryAnalyser(texte, out var montant));
        Assert.Equal(attendu, montant);
    }

    [Theory]
    [InlineData("45.000")]
    [InlineData("45,5")]
    [InlineData("-100")]
    [InlineData("abc")]
    [InlineData("45 000 euros")]
    [InlineData("F")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("1234567890123")]
    public void Une_saisie_ambigue_ou_illisible_est_refusee_plutot_que_mal_lue(string texte)
    {
        Assert.False(MontantsFcfa.TryAnalyser(texte, out _));
    }

    [Fact]
    public void Un_montant_affiche_se_relit_a_l_identique()
    {
        Assert.True(MontantsFcfa.TryAnalyser(MontantsFcfa.Formater(1234567m), out var montant));
        Assert.Equal(1234567m, montant);
    }

    // ---------- Tarifs ----------

    [Fact]
    public void Un_montant_absent_est_signale_avec_la_facon_de_le_saisir()
    {
        Assert.Equal("Saisissez le montant en chiffres, sans point ni virgule (ex. 45000 ou 45 000).", ReglesTarif.ValiderMontant(null).Erreur("Montant"));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Un_montant_nul_ou_negatif_est_refuse(int montant)
    {
        Assert.Equal("Le montant doit être supérieur à 0 FCFA.", ReglesTarif.ValiderMontant(montant).Erreur("Montant"));
    }

    [Fact]
    public void Un_montant_avec_centimes_est_refuse()
    {
        Assert.Equal("Le montant s'exprime en FCFA entiers, sans centimes (ex. 45 000).", ReglesTarif.ValiderMontant(1000.5m).Erreur("Montant"));
    }

    [Fact]
    public void Un_montant_au_dela_du_plafond_est_refuse_et_le_plafond_lui_meme_est_accepte()
    {
        var attendu = $"Le montant ne peut pas dépasser {MontantsFcfa.Formater(ReglesTarif.MontantMaximum)}. Vérifiez le nombre de zéros.";

        Assert.Equal(attendu, ReglesTarif.ValiderMontant(10_000_001m).Erreur("Montant"));
        Assert.True(ReglesTarif.ValiderMontant(ReglesTarif.MontantMaximum).EstValide);
    }

    [Fact]
    public void Au_dela_de_deux_millions_le_montant_est_accepte_avec_un_avertissement()
    {
        var sansAlerte = ReglesTarif.ValiderMontant(2_000_000m);
        var avecAlerte = ReglesTarif.ValiderMontant(2_000_001m);

        Assert.True(sansAlerte.EstValide);
        Assert.Null(sansAlerte.Avertissement("Montant"));
        Assert.True(avecAlerte.EstValide);
        Assert.Contains("vérifiez qu'il n'y a pas un zéro de trop", avecAlerte.Avertissement("Montant"));
    }

    [Fact]
    public void Un_tarif_incomplet_signale_chaque_champ_manquant()
    {
        var resultat = ReglesTarif.Valider(null, Guid.Empty, null, 45000m);

        Assert.Equal("Choisissez le type de frais.", resultat.Erreur("Type"));
        Assert.Equal("Choisissez la période.", resultat.Erreur("Periode"));
        Assert.Equal("Choisissez le niveau de classe concerné par ce tarif.", resultat.Erreur("Niveau"));
        Assert.Null(resultat.Erreur("Montant"));
    }

    [Fact]
    public void Un_tarif_complet_est_valide()
    {
        Assert.True(ReglesTarif.Valider(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 45000m).EstValide);
    }

    [Theory]
    [InlineData("ANNUEL", "Annuel", true)]
    [InlineData("ANNUEL_2", "Annuel bis", true)]
    [InlineData("PERIODE", "Année scolaire", true)]
    [InlineData("TRIMESTRE_1", "Trimestre 1", false)]
    [InlineData("MENSUEL", "Mensuel", false)]
    public void EstAnnuelle_reconnait_la_periode_annuelle(string code, string libelle, bool attendu) =>
        Assert.Equal(attendu, ReglesPeriodeFrais.EstAnnuelle(code, libelle));
}
