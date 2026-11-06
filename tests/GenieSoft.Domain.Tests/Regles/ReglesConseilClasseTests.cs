using GenieSoft.Domain.Regles;
using Xunit;

namespace GenieSoft.Domain.Tests.Regles;

/// <summary>Les règles du conseil de classe et des appréciations de matière (RAPPORT.md §121) : les mêmes phrases sous le champ de la modale, dans le
/// service local et dans les entités du Domaine.</summary>
public class ReglesConseilClasseTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Élève sérieux, doit poursuivre ses efforts.")]
    public void Une_appreciation_vide_ou_courte_est_valide(string? texte)
    {
        Assert.True(ReglesConseilClasse.ValiderAppreciation(texte).EstValide);
    }

    [Fact]
    public void Une_appreciation_est_limitee_a_200_caracteres()
    {
        Assert.True(ReglesConseilClasse.ValiderAppreciation(new string('x', 200)).EstValide);

        var trop = ReglesConseilClasse.ValiderAppreciation(new string('x', 201));

        Assert.Equal("L'appréciation ne peut pas dépasser 200 caractères.", trop.Erreur(ReglesConseilClasse.ChampAppreciation));
    }

    [Fact]
    public void Les_espaces_en_trop_ne_comptent_pas()
    {
        Assert.True(ReglesConseilClasse.ValiderAppreciation("   " + new string('x', 200) + "   ").EstValide);
    }

    [Theory]
    [InlineData("<b>Bien</b>")]
    [InlineData("Très bien > attendu")]
    public void Une_appreciation_sans_balisage(string texte)
    {
        var resultat = ReglesConseilClasse.ValiderAppreciation(texte);

        Assert.Equal("L'appréciation ne peut contenir ni chevrons ni caractères de contrôle.", resultat.Erreur(ReglesConseilClasse.ChampAppreciation));
    }

    [Fact]
    public void L_appreciation_generale_est_limitee_a_300_caracteres()
    {
        Assert.True(ReglesConseilClasse.ValiderAppreciationGenerale(new string('x', 300)).EstValide);

        var trop = ReglesConseilClasse.ValiderAppreciationGenerale(new string('x', 301));

        Assert.Equal("L'appréciation générale ne peut pas dépasser 300 caractères.", trop.Erreur(ReglesConseilClasse.ChampAppreciationGenerale));
    }

    [Theory]
    [InlineData("Félicitations", "félicitations ", false)]
    [InlineData("Félicitations", "Felicitations", false)]
    [InlineData(null, "", false)]
    [InlineData(null, "  ", false)]
    [InlineData("Passe", "Redouble", true)]
    [InlineData(null, "Passe", true)]
    [InlineData("Passe", null, true)]
    public void Un_ecart_se_voit_sans_tenir_compte_de_la_casse_ni_des_accents(string? propose, string? retenu, bool attendu)
    {
        Assert.Equal(attendu, ReglesConseilClasse.EstEcart(propose, retenu));
    }

    [Fact]
    public void Sans_ecart_le_motif_n_est_pas_demande()
    {
        Assert.True(ReglesConseilClasse.ValiderMotifEcart(ecart: false, motif: null).EstValide);
        Assert.True(ReglesConseilClasse.ValiderMotifEcart(ecart: false, motif: "n'importe quoi").EstValide);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("123456789")]
    public void Un_ecart_exige_un_motif_de_10_caracteres_au_moins(string? motif)
    {
        var resultat = ReglesConseilClasse.ValiderMotifEcart(ecart: true, motif);

        Assert.Equal("Indiquez pourquoi ce choix diffère de la proposition (10 caractères au moins).", resultat.Erreur(ReglesConseilClasse.ChampMotifEcart));
    }

    [Fact]
    public void Dix_caracteres_suffisent()
    {
        Assert.True(ReglesConseilClasse.ValiderMotifEcart(ecart: true, "1234567890").EstValide);
        Assert.True(ReglesConseilClasse.ValiderMotifEcart(ecart: true, "  trop   court  ").EstValide);
    }

    [Fact]
    public void Le_motif_d_un_ecart_est_limite_a_300_caracteres_et_sans_balisage()
    {
        Assert.True(ReglesConseilClasse.ValiderMotifEcart(ecart: true, new string('x', 300)).EstValide);
        Assert.Equal("Le motif ne peut pas dépasser 300 caractères.",
            ReglesConseilClasse.ValiderMotifEcart(ecart: true, new string('x', 301)).Erreur(ReglesConseilClasse.ChampMotifEcart));
        Assert.Equal("Le motif ne peut contenir ni chevrons ni caractères de contrôle.",
            ReglesConseilClasse.ValiderMotifEcart(ecart: true, "<script>alert(1)</script>").Erreur(ReglesConseilClasse.ChampMotifEcart));
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData("", true)]
    [InlineData("Bien", true)]
    [InlineData(" bien ", true)]
    [InlineData("Excellent", false)]
    public void Un_choix_est_vide_ou_dans_la_liste_du_modele(string? choix, bool attendu)
    {
        Assert.Equal(attendu, ReglesConseilClasse.EstChoixValide(choix, ["Bien", "Passable", "Mal"]));
    }

    [Fact]
    public void Sans_note_de_conduite_rien_n_est_exige() =>
        Assert.True(ReglesConseilClasse.ValiderNoteConduite(null, null, 18m).EstValide);

    [Fact]
    public void Une_note_de_conduite_sans_defaut_d_ecole_est_refusee() =>
        Assert.Equal("L'école n'a pas de note de conduite par défaut : la conduite se note par des évaluations.",
            ReglesConseilClasse.ValiderNoteConduite(14m, "Motif", null).Erreur(ReglesConseilClasse.ChampNoteConduite));

    [Theory]
    [InlineData(19, "La note de conduite doit être comprise entre 0 et 18.")]
    [InlineData(-1, "La note de conduite doit être comprise entre 0 et 18.")]
    [InlineData(12.345, "La note de conduite a deux décimales au plus.")]
    public void Une_note_de_conduite_hors_bornes_est_refusee(double note, string message) =>
        Assert.Equal(message, ReglesConseilClasse.ValiderNoteConduite((decimal)note, "Exclusion", 18m).Erreur(ReglesConseilClasse.ChampNoteConduite));

    [Fact]
    public void Une_baisse_de_conduite_demande_un_motif_de_200_caracteres_au_plus()
    {
        Assert.Equal("Indiquez le motif de la baisse de conduite.",
            ReglesConseilClasse.ValiderNoteConduite(14m, "  ", 18m).Erreur(ReglesConseilClasse.ChampMotifConduite));
        Assert.Equal("Le motif de la baisse de conduite ne peut pas dépasser 200 caractères.",
            ReglesConseilClasse.ValiderNoteConduite(14m, new string('x', 201), 18m).Erreur(ReglesConseilClasse.ChampMotifConduite));
        Assert.True(ReglesConseilClasse.ValiderNoteConduite(14m, "Exclusion de trois jours", 18m).EstValide);
    }
}
