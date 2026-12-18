using GenieSoft.Domain.Regles;
using Xunit;

namespace GenieSoft.Domain.Tests.Regles;

public class ReglesNomClasseTests
{
    [Theory]
    [InlineData("3e A", "3ème A")]
    [InlineData("3e A", "3 ème A")]
    [InlineData("3e A", "3eA")]
    [InlineData("3e A", "3èmeA")]
    [InlineData("3e A", "3EME-A")]
    [InlineData("3e A", "3° A")]
    [InlineData("3e A", "3º A")]
    [InlineData("3e A", "3ᵉ A")]
    [InlineData("3e A", "3ième A")]
    [InlineData("3e A", "Troisième A")]
    [InlineData("3e A", "3A")]
    [InlineData("3ème A", "  3ème   a ")]
    [InlineData("6e1", "6ème 1")]
    [InlineData("Tle D1", "Terminale D1")]
    [InlineData("Tle D1", "Terminal D1")]
    [InlineData("Terminale A", "TerminaleA")]
    [InlineData("1ère S", "1re S")]
    [InlineData("1ère S", "Première S")]
    [InlineData("2nde A", "2de A")]
    [InlineData("2nde A", "Seconde A")]
    [InlineData("2ndeB", "2nde B")]
    [InlineData("Seconde E", "2nde E")]
    [InlineData("3ème E", "3e E")]
    [InlineData("Grande section A", "GS A")]
    [InlineData("CM1 A", "CM1A")]
    [InlineData("CAP Électricité A", "CAP ElectricitéA")]
    public void Deux_ecritures_du_meme_nom_de_classe_ont_la_meme_cle(string nom, string autreEcriture)
    {
        Assert.Equal(ReglesNomClasse.Cle(nom), ReglesNomClasse.Cle(autreEcriture));
    }

    [Theory]
    [InlineData("3e A", "3e B")]
    [InlineData("3e A", "4e A")]
    [InlineData("3ème A", "Quatrième A")]
    [InlineData("CM2 A", "CM1 A")]
    [InlineData("6e1", "6e2")]
    [InlineData("Tle D1", "Tle D2")]
    [InlineData("1ère C", "1ère D")]
    [InlineData("2nde E", "2nde")]
    [InlineData("3ème E", "3ème")]
    [InlineData("CE1 E", "CE1")]
    [InlineData("Petite section A", "Grande section A")]
    public void Deux_classes_differentes_ont_des_cles_differentes(string nom, string autreNom)
    {
        Assert.NotEqual(ReglesNomClasse.Cle(nom), ReglesNomClasse.Cle(autreNom));
    }

    [Fact]
    public void Le_meme_nom_est_refuse()
    {
        Assert.Equal(
            "Une classe « 3ème A » existe déjà dans cette année scolaire : deux classes ne peuvent pas porter le même nom.",
            ReglesNomClasse.Doublon("3ème A", ["3ème B", "3ème A"]));
    }

    [Fact]
    public void Le_meme_nom_ecrit_autrement_est_refuse_en_le_disant()
    {
        Assert.Equal(
            "Une classe « 3ème A » existe déjà dans cette année scolaire : « 3e A » est le même nom écrit autrement, et deux classes ne peuvent pas porter le même nom.",
            ReglesNomClasse.Doublon("3e A", ["3ème A"]));
    }

    [Fact]
    public void Un_nom_nouveau_ou_vide_n_est_pas_un_doublon()
    {
        Assert.Null(ReglesNomClasse.Doublon("3ème C", ["3ème A", "3ème B", "4ème C"]));
        Assert.Null(ReglesNomClasse.Doublon("   ", ["3ème A"]));
    }
}
