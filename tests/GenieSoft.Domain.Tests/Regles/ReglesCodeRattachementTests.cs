using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Regles;
using Xunit;

namespace GenieSoft.Domain.Tests.Regles;

/// <summary>Code de rattachement d'un poste à son école (2026-10-28) : dicté au téléphone, saisi au premier lancement.</summary>
public class ReglesCodeRattachementTests
{
    [Fact]
    public void Un_nouveau_code_a_8_caracteres_sans_lettre_ni_chiffre_ambigu()
    {
        var code = ReglesCodeRattachement.Nouveau();

        Assert.Equal(8, code.Length);
        Assert.All(code, c => Assert.Contains(c, CodeVerificationCarte.Alphabet));
        Assert.True(ReglesCodeRattachement.EstBienForme(code));
    }

    [Fact]
    public void Deux_codes_tires_de_suite_different()
    {
        Assert.NotEqual(ReglesCodeRattachement.Nouveau(), ReglesCodeRattachement.Nouveau());
    }

    [Theory]
    [InlineData("k7pm-4xq2")]
    [InlineData(" K7PM 4XQ2 ")]
    [InlineData("K7PM4XQ2")]
    public void La_saisie_ignore_casse_espaces_et_tiret(string saisie)
    {
        Assert.Equal("K7PM4XQ2", ReglesCodeRattachement.Normaliser(saisie));
    }

    [Theory]
    [InlineData("K7PM4XQ")]      // trop court
    [InlineData("K7PM4XQ22")]    // trop long
    [InlineData("K0PM4XQ2")]     // 0 : jamais tiré, confondu avec O
    [InlineData("K1PM4XQ2")]     // 1 : jamais tiré, confondu avec I
    public void Un_code_mal_forme_est_reconnu_sans_consulter_le_serveur(string saisie)
    {
        Assert.False(ReglesCodeRattachement.EstBienForme(ReglesCodeRattachement.Normaliser(saisie)));
    }

    [Fact]
    public void Le_code_s_affiche_en_deux_groupes_de_quatre()
    {
        Assert.Equal("K7PM-4XQ2", ReglesCodeRattachement.Afficher("K7PM4XQ2"));
    }

    [Fact]
    public void Une_ecole_recoit_un_code_bien_forme()
    {
        var etablissementId = Guid.NewGuid();
        var maintenant = new DateTime(2026, 10, 28, 9, 0, 0, DateTimeKind.Utc);

        var code = new CodeRattachementEtablissement(etablissementId, maintenant);

        Assert.Equal(etablissementId, code.EtablissementId);
        Assert.True(ReglesCodeRattachement.EstBienForme(code.Code));
        Assert.Equal(maintenant, code.CreeLe);
    }

    [Fact]
    public void Un_code_sans_ecole_est_refuse()
    {
        Assert.Throws<DomainException>(() => new CodeRattachementEtablissement(Guid.Empty, DateTime.UtcNow));
    }
}
