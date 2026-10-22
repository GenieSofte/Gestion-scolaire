using GenieSoft.Domain.Regles;

namespace GenieSoft.Domain.Tests.Regles;

public class ReglesClassementTests
{
    [Fact]
    public void Classer_donne_le_meme_rang_aux_ex_aequo_et_saute_le_rang_suivant()
    {
        var rangs = ReglesClassement.Classer(new[] { ("A", 15m), ("B", 12.4m), ("C", 12.4m), ("D", 9m) });

        Assert.Equal(new Rang(1, false), rangs["A"]);
        Assert.Equal(new Rang(2, true), rangs["B"]);
        Assert.Equal(new Rang(2, true), rangs["C"]);
        Assert.Equal(new Rang(4, false), rangs["D"]);
    }

    [Fact]
    public void Classer_considere_egales_deux_moyennes_identiques_a_laffichage()
    {
        // 12,404 et 12,399 s'affichent toutes deux 12,40 : un parent ne comprendrait pas deux rangs différents.
        var rangs = ReglesClassement.Classer(new[] { ("A", 12.404m), ("B", 12.399m) });

        Assert.Equal(1, rangs["A"].Valeur);
        Assert.Equal(1, rangs["B"].Valeur);
    }

    [Fact]
    public void Classer_retourne_vide_sans_valeur()
    {
        Assert.Empty(ReglesClassement.Classer(Array.Empty<(string, decimal)>()));
    }

    [Theory]
    [InlineData(296.625, 296.63)]
    [InlineData(10.98611, 10.99)]
    [InlineData(4.4423, 4.44)]
    [InlineData(12.375, 12.38)]
    public void Arrondir_arrondit_a_deux_decimales_au_plus_proche(decimal valeur, decimal attendu)
    {
        Assert.Equal(attendu, ReglesClassement.Arrondir(valeur));
    }

    [Theory]
    [InlineData(1, null, "1er")]
    [InlineData(1, "M", "1er")]
    [InlineData(1, "F", "1re")]
    [InlineData(1, " f ", "1re")]
    [InlineData(2, "F", "2e")]
    [InlineData(20, null, "20e")]
    public void FormaterRang_ecrit_1er_ou_1re_puis_e(int rang, string? sexe, string attendu)
    {
        Assert.Equal(attendu, ReglesClassement.FormaterRang(rang, sexe));
    }
}
