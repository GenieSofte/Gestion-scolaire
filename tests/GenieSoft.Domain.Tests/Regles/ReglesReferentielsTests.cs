using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Regles;
using Xunit;

namespace GenieSoft.Domain.Tests.Regles;

public class ReglesReferentielsTests
{
    // ---------- Niveaux ----------

    [Fact]
    public void Un_nom_de_niveau_vide_est_refuse_avec_un_exemple()
    {
        Assert.Equal("Le nom est obligatoire (ex. « 6ème »).", ReglesNiveauClasse.Valider(" ", Cycle.College, []).Erreur("Nom"));
    }

    [Fact]
    public void Un_niveau_est_unique_dans_son_cycle_mais_pas_entre_cycles()
    {
        var existants = new[] { new NiveauExistant(Guid.NewGuid(), "6ème", Cycle.College) };

        var memeCycle = ReglesNiveauClasse.Valider("6EME", Cycle.College, existants);
        var autreCycle = ReglesNiveauClasse.Valider("6EME", Cycle.Lycee, existants);

        Assert.Equal("Un niveau nommé 6EME existe déjà dans le cycle Collège.", memeCycle.Erreur("Nom"));
        Assert.True(autreCycle.EstValide);
    }

    [Fact]
    public void Un_cycle_accepte_vingt_niveaux_au_plus_mais_pas_a_la_modification()
    {
        var existants = Enumerable.Range(1, 20).Select(i => new NiveauExistant(Guid.NewGuid(), $"N{i}", Cycle.Primaire)).ToList();

        var creation = ReglesNiveauClasse.Valider("N21", Cycle.Primaire, existants);
        var renommage = ReglesNiveauClasse.Valider("N1 bis", Cycle.Primaire, existants, ignorerId: existants[0].Id);

        Assert.Equal("Le cycle Primaire compte déjà 20 niveaux : c'est le maximum.", creation.Erreur("Nom"));
        Assert.True(renommage.EstValide);
    }

    [Theory]
    [InlineData(Cycle.Prescolaire, "Jardin d'enfants")]
    [InlineData(Cycle.Primaire, "Primaire")]
    [InlineData(Cycle.College, "Collège")]
    [InlineData(Cycle.Lycee, "Lycée")]
    public void Le_libelle_des_cycles_est_en_francais(Cycle cycle, string libelle)
    {
        Assert.Equal(libelle, ReglesNiveauClasse.LibelleCycle(cycle));
    }

    // ---------- Types d'évaluation ----------

    private static readonly TypeEvaluationExistant Examen = new(Guid.NewGuid(), "EXAMEN", "Examen", true);

    [Fact]
    public void Un_code_est_normalise_en_majuscules_et_unique_face_aux_types_systeme()
    {
        var resultat = ReglesTypeEvaluation.Valider("examen", "Mon examen", [Examen]);

        Assert.Equal("Ce code est réservé à un type fourni par GénieSchool. Choisissez-en un autre.", resultat.Erreur("Code"));
        Assert.Equal("EXAMEN", ReglesTypeEvaluation.NormaliserCode("  examen "));
    }

    [Theory]
    [InlineData("T P")]
    [InlineData("TÉ")]
    [InlineData("-TP")]
    public void Un_code_avec_espace_accent_ou_tiret_initial_est_refuse(string code)
    {
        Assert.StartsWith("Le code ne peut contenir que", ReglesTypeEvaluation.Valider(code, "Test", []).Erreur("Code"));
    }

    [Fact]
    public void Le_code_se_propose_d_apres_le_libelle()
    {
        Assert.Equal("TRAVAUX_PRATIQUES", ReglesTypeEvaluation.SuggererCode("Travaux pratiques"));
    }

    [Fact]
    public void Au_renommage_le_code_n_est_ni_demande_ni_controle()
    {
        var existant = new TypeEvaluationExistant(Guid.NewGuid(), "TP", "Travaux pratiques", false);

        var resultat = ReglesTypeEvaluation.Valider(null, "Travaux pratiques notés", [existant, Examen], ignorerId: existant.Id, verifierCode: false);

        Assert.True(resultat.EstValide);
    }

    [Fact]
    public void Un_libelle_equivalent_est_refuse()
    {
        Assert.Equal("Un type équivalent existe déjà.", ReglesTypeEvaluation.Valider("TP", "EXAMEN", [Examen]).Erreur("Libelle"));
    }

    // ---------- Statuts ----------

    [Fact]
    public void Un_statut_vide_cite_l_exemple_fourni()
    {
        Assert.Equal("Le libellé est obligatoire (ex. « Transféré »).", ReglesStatut.Valider("", [], "Transféré").Erreur("Libelle"));
    }

    [Fact]
    public void Un_libelle_sans_lettre_ni_chiffre_est_refuse()
    {
        Assert.Equal("Ce libellé doit contenir au moins une lettre ou un chiffre.", ReglesStatut.Valider("---", [], "X").Erreur("Libelle"));
    }

    [Fact]
    public void Un_statut_est_un_doublon_par_son_code_derive_ou_par_son_libelle_normalise()
    {
        var existants = new[] { new StatutExistant("TRANSFERE", "Transféré", true) };

        Assert.Equal("Un statut équivalent existe déjà.", ReglesStatut.Valider("transfere", existants, "X").Erreur("Libelle"));
        Assert.Equal("Un statut équivalent existe déjà.", ReglesStatut.Valider("TRANSFÉRÉ", existants, "X").Erreur("Libelle"));
        Assert.True(ReglesStatut.Valider("Exclu", existants, "X").EstValide);
    }

    // ---------- Filières ----------

    [Fact]
    public void Une_filiere_exige_un_type_et_un_nom_unique_dans_ce_type()
    {
        var type = Guid.NewGuid();
        var autreType = Guid.NewGuid();
        var existantes = new[] { new FiliereExistante(Guid.NewGuid(), "Électricité", type) };

        Assert.Equal("Choisissez d'abord un type de filière (ou créez-en un).", ReglesFiliere.ValiderFiliere("X", null, existantes).Erreur("TypeFiliere"));
        Assert.Equal("Une filière nommée electricite existe déjà dans ce type.", ReglesFiliere.ValiderFiliere("electricite", type, existantes).Erreur("Nom"));
        Assert.True(ReglesFiliere.ValiderFiliere("electricite", autreType, existantes).EstValide);
    }

    [Fact]
    public void Un_type_de_filiere_a_un_code_en_majuscules_unique_et_un_nom_unique()
    {
        var existants = new[] { new TypeFiliereExistant("CAP", "Certificat d'aptitude professionnelle", true) };

        Assert.Equal("Ce code est réservé à un type fourni par GénieSchool. Choisissez-en un autre.", ReglesFiliere.ValiderTypeFiliere("cap", "Autre", existants).Erreur("Code"));
        Assert.StartsWith("Le code ne peut contenir que", ReglesFiliere.ValiderTypeFiliere("MON TYPE", "Autre", existants).Erreur("Code"));
        Assert.Equal("Un type de filière équivalent existe déjà.", ReglesFiliere.ValiderTypeFiliere("CFPT", "certificat d'aptitude professionnelle", existants).Erreur("Nom"));
        Assert.True(ReglesFiliere.ValiderTypeFiliere("cfpt", "Formation courte", existants).EstValide);
    }

    // ---------- Réglages ----------

    [Fact]
    public void Des_reglages_dans_les_bornes_sont_acceptes()
    {
        Assert.True(ReglesParametresAcademiques.Valider(9.75m, 5, 60).EstValide);
        Assert.True(ReglesParametresAcademiques.Valider(0m, 0, 1).EstValide);
        Assert.True(ReglesParametresAcademiques.Valider(20m, 365, 500).EstValide);
    }

    [Theory]
    [InlineData(-0.25, "Le seuil doit être compris entre 0 et 20.")]
    [InlineData(20.25, "Le seuil doit être compris entre 0 et 20.")]
    [InlineData(10.1, "Le seuil doit être un multiple de 0,25 (par exemple 9,75 ou 10).")]
    public void Un_seuil_hors_bornes_ou_hors_pas_est_refuse(double seuil, string message)
    {
        Assert.Equal(message, ReglesParametresAcademiques.Valider((decimal)seuil, 5, 60).Erreur("Seuil"));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(366)]
    [InlineData(2.5)]
    public void Un_delai_non_entier_ou_hors_bornes_est_refuse(double delai)
    {
        Assert.Equal("Le délai doit être un nombre entier de jours compris entre 0 et 365.", ReglesParametresAcademiques.Valider(10m, (decimal)delai, 60).Erreur("Delai"));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(501)]
    [InlineData(10.5)]
    public void Une_capacite_non_entiere_ou_hors_bornes_est_refusee(double capacite)
    {
        Assert.Equal("La capacité doit être un nombre entier compris entre 1 et 500.", ReglesParametresAcademiques.Valider(10m, 5, (decimal)capacite).Erreur("Capacite"));
    }

    [Fact]
    public void Un_champ_efface_donne_un_message_qui_dit_quoi_saisir()
    {
        var resultat = ReglesParametresAcademiques.Valider(null, null, null);

        Assert.Equal("Indiquez le seuil de passage (un nombre entre 0 et 20).", resultat.Erreur("Seuil"));
        Assert.Equal("Indiquez le délai en jours (un nombre entier entre 0 et 365).", resultat.Erreur("Delai"));
        Assert.Equal("Indiquez la capacité maximale d'une classe (un nombre entier entre 1 et 500).", resultat.Erreur("Capacite"));
    }
}
