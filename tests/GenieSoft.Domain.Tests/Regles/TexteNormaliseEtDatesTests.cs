using GenieSoft.Domain.Regles;
using Xunit;

namespace GenieSoft.Domain.Tests.Regles;

public class TexteNormaliseEtDatesTests
{
    [Theory]
    [InlineData(null, "")]
    [InlineData("   ", "")]
    [InlineData("  6ème  ", "6ème")]
    [InlineData("Travaux   pratiques\tnotés\n", "Travaux pratiques notés")]
    public void Nettoyer_retire_les_espaces_de_bord_et_reduit_les_espaces_multiples(string? entree, string attendu)
    {
        Assert.Equal(attendu, TexteNormalise.Nettoyer(entree));
    }

    [Theory]
    [InlineData("6ème", "6EME")]
    [InlineData("6 EME", "6EME")]
    [InlineData("Électricité-Auto", "ELECTRICITEAUTO")]
    [InlineData("  ", "")]
    public void Cle_ignore_la_casse_les_accents_les_espaces_et_la_ponctuation(string entree, string attendu)
    {
        Assert.Equal(attendu, TexteNormalise.Cle(entree));
    }

    [Fact]
    public void Deux_ecritures_du_meme_nom_ont_la_meme_cle()
    {
        Assert.Equal(TexteNormalise.Cle("Cours Élémentaire 1"), TexteNormalise.Cle("cours elementaire1"));
    }

    [Theory]
    [InlineData("Transféré à l'étranger", "TRANSFERE_A_L_ETRANGER")]
    [InlineData("  Abandon ", "ABANDON")]
    [InlineData("Élève   exclu !", "ELEVE_EXCLU")]
    [InlineData("---", "")]
    public void CodeDepuisLibelle_met_en_majuscules_retire_les_accents_et_remplace_les_separateurs(string entree, string attendu)
    {
        Assert.Equal(attendu, TexteNormalise.CodeDepuisLibelle(entree));
    }

    [Fact]
    public void CodeDepuisLibelle_est_borne_a_cinquante_caracteres()
    {
        Assert.Equal(50, TexteNormalise.CodeDepuisLibelle(new string('a', 120)).Length);
    }

    [Theory]
    [InlineData("Lycée technique", false)]
    [InlineData("Niveau 1", false)]
    [InlineData("<script>", true)]
    [InlineData("Niveau\u0000", true)]
    [InlineData("Niveau​", true)]   // espace de largeur nulle
    [InlineData("Niveau‮", true)]   // inversion du sens d'écriture
    public void ContientCaracteresInterdits_repere_les_controles_les_invisibles_et_les_chevrons(string texte, bool attendu)
    {
        Assert.Equal(attendu, TexteNormalise.ContientCaracteresInterdits(texte));
    }

    [Fact]
    public void Enregistrable_ramene_la_veille_a_23h_au_jour_voulu()
    {
        // 01/09 à minuit en UTC+1 donne le 31/08 à 23:00 en UTC : le jour voulu est bien le 1er septembre.
        var veilleAVingtTroisHeures = new DateTime(2026, 8, 31, 23, 0, 0, DateTimeKind.Utc);

        Assert.Equal(new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc), DatesCalendaires.Enregistrable(veilleAVingtTroisHeures));
    }

    [Theory]
    [InlineData(2026, 9, 1, 0, 2026, 9, 1)]
    [InlineData(2026, 9, 1, 5, 2026, 9, 1)]
    [InlineData(2026, 9, 1, 12, 2026, 9, 2)]
    [InlineData(2026, 8, 31, 23, 2026, 9, 1)]
    public void Normaliser_arrondit_a_midi_dans_les_deux_sens(int a, int m, int j, int heure, int ea, int em, int ej)
    {
        Assert.Equal(new DateTime(ea, em, ej), DatesCalendaires.Normaliser(new DateTime(a, m, j, heure, 0, 0, DateTimeKind.Utc)));
    }

    [Fact]
    public void DepuisSelecteur_garde_le_jour_choisi_quel_que_soit_le_decalage()
    {
        foreach (var decalage in new[] { -8, 0, 1, 9 })
        {
            var choix = new DateTimeOffset(2027, 6, 30, 0, 0, 0, TimeSpan.FromHours(decalage));

            Assert.Equal(new DateTime(2027, 6, 30, 0, 0, 0, DateTimeKind.Utc), DatesCalendaires.DepuisSelecteur(choix));
        }
    }

    [Fact]
    public void VersSelecteur_affiche_exactement_le_jour_enregistre()
    {
        var affiche = DatesCalendaires.VersSelecteur(new DateTime(2026, 8, 31, 23, 0, 0, DateTimeKind.Utc));

        Assert.Equal(new DateTime(2026, 9, 1), affiche.Date);
    }
}
