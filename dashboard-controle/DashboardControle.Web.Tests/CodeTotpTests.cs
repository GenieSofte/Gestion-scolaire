using DashboardControle.Web.Services;

namespace DashboardControle.Web.Tests;

/// <summary>Codes à usage unique basés sur le temps (TOTP, RFC 6238) — les vecteurs de l'annexe B de la norme, ramenés à 6 chiffres comme
/// les affichent les applications d'authentification (Google Authenticator, Microsoft Authenticator, Aegis…).</summary>
public class CodeTotpTests
{
    // Secret ASCII « 12345678901234567890 » de la RFC, en Base32.
    private const string SecretRfc = "GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ";

    [Theory]
    [InlineData(59L, "287082")]
    [InlineData(1111111109L, "081804")]
    [InlineData(1111111111L, "050471")]
    [InlineData(1234567890L, "005924")]
    [InlineData(2000000000L, "279037")]
    [InlineData(20000000000L, "353130")]
    public void Les_codes_sont_ceux_de_la_norme(long secondesUnix, string attendu)
    {
        Assert.Equal(attendu, CodeTotp.Calculer(SecretRfc, DateTimeOffset.FromUnixTimeSeconds(secondesUnix)));
    }

    [Fact]
    public void Un_code_est_accepte_dans_sa_periode_et_les_voisines_mais_pas_au_dela()
    {
        var maintenant = DateTimeOffset.FromUnixTimeSeconds(1234567890);
        var code = CodeTotp.Calculer(SecretRfc, maintenant);

        Assert.NotNull(CodeTotp.Verifier(SecretRfc, code, maintenant));
        Assert.NotNull(CodeTotp.Verifier(SecretRfc, code, maintenant.AddSeconds(30)));
        Assert.NotNull(CodeTotp.Verifier(SecretRfc, code, maintenant.AddSeconds(-30)));
        Assert.Null(CodeTotp.Verifier(SecretRfc, code, maintenant.AddSeconds(90)));
    }

    [Theory]
    [InlineData("")]
    [InlineData("12345")]
    [InlineData("1234567")]
    [InlineData("abcdef")]
    public void Une_saisie_mal_formee_est_refusee(string saisie)
    {
        Assert.Null(CodeTotp.Verifier(SecretRfc, saisie, DateTimeOffset.UtcNow));
    }

    [Fact]
    public void Les_espaces_de_la_saisie_sont_ignores()
    {
        var maintenant = DateTimeOffset.FromUnixTimeSeconds(59);
        Assert.NotNull(CodeTotp.Verifier(SecretRfc, " 287 082 ", maintenant));
    }

    [Fact]
    public void Un_secret_genere_est_aleatoire_et_lisible_en_base32()
    {
        var a = CodeTotp.GenererSecret();
        var b = CodeTotp.GenererSecret();

        Assert.NotEqual(a, b);
        Assert.Equal(32, a.Length); // 20 octets = 160 bits, recommandé par la RFC 4226
        Assert.Matches("^[A-Z2-7]+$", a);
        Assert.Equal(6, CodeTotp.Calculer(a, DateTimeOffset.UtcNow).Length);
    }

    [Fact]
    public void L_adresse_de_configuration_porte_l_emetteur_le_compte_et_le_secret()
    {
        var uri = CodeTotp.AdresseConfiguration("JBSWY3DPEHPK3PXP", "operateur");

        Assert.StartsWith("otpauth://totp/G%C3%A9nieSchool%20Contr%C3%B4le:operateur?", uri);
        Assert.Contains("secret=JBSWY3DPEHPK3PXP", uri);
        Assert.Contains("issuer=G%C3%A9nieSchool%20Contr%C3%B4le", uri);
    }
}
