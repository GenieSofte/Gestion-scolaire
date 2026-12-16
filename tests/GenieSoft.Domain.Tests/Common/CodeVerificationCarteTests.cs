using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using Xunit;

namespace GenieSoft.Domain.Tests.Common;

/// <summary>Code de contrôle de la carte scolaire (RAPPORT.md §127.7, lot 6) : HMAC du numéro par la clé de l'école, 8 caractères sans ambiguïté, et le
/// contenu du QR, sans aucune donnée personnelle.</summary>
public class CodeVerificationCarteTests
{
    private const string Cle = "000102030405060708090a0b0c0d0e0f101112131415161718191a1b1c1d1e1f";
    private const string Numero = "CSB-0042-2026-1";

    [Fact]
    public void Le_code_est_stable_de_8_caracteres_sans_ambiguite()
    {
        var code = CodeVerificationCarte.Calculer(Cle, Numero);

        Assert.Equal(code, CodeVerificationCarte.Calculer(Cle, Numero));
        Assert.Equal(8, code.Length);
        Assert.All(code, c => Assert.Contains(c, CodeVerificationCarte.Alphabet));
        Assert.DoesNotContain('0', code);
        Assert.DoesNotContain('O', code);
        Assert.DoesNotContain('1', code);
        Assert.DoesNotContain('I', code);
    }

    [Fact]
    public void Une_autre_cle_ou_un_autre_numero_donne_un_autre_code()
    {
        var code = CodeVerificationCarte.Calculer(Cle, Numero);

        Assert.NotEqual(code, CodeVerificationCarte.Calculer(Cle.Replace("1f", "20"), Numero));
        Assert.NotEqual(code, CodeVerificationCarte.Calculer(Cle, "CSB-0042-2026-2"));
    }

    [Fact]
    public void Le_contenu_du_QR_ne_porte_que_des_majuscules_et_des_chiffres_et_se_relit()
    {
        const string numero = "CSB-0142 · 26 · 1";
        var contenu = CodeVerificationCarte.ContenuQr(Cle, numero);

        Assert.Matches("^GSC1[2-9A-HJ-NP-Z]+$", contenu);
        Assert.Equal((numero, CodeVerificationCarte.Calculer(Cle, numero)), CodeVerificationCarte.LireQr(contenu));
        Assert.Equal((numero, CodeVerificationCarte.Calculer(Cle, numero)), CodeVerificationCarte.LireQr($"  {contenu.ToLowerInvariant()}\r\n"));
    }

    [Fact]
    public void Le_code_s_affiche_en_deux_groupes()
    {
        var code = CodeVerificationCarte.Calculer(Cle, Numero);

        Assert.Equal($"{code[..4]}-{code[4..]}", CodeVerificationCarte.Afficher(code));
    }

    [Theory]
    [InlineData("")]
    [InlineData("CSB-0042-2026-1")]
    [InlineData("GSC1ABCDEFGH")]
    [InlineData("GSC1!!!!ABCDEFGH")]
    public void Une_saisie_qui_n_est_pas_un_QR_de_carte_n_est_pas_lue(string saisie) => Assert.Null(CodeVerificationCarte.LireQr(saisie));

    [Theory]
    [InlineData("WZF-2026-0001-26-1")]
    [InlineData("WZF2026000126 1")]
    [InlineData("wzf20260001261")]
    [InlineData("WZF-2026-0001 · 26 · 1")] // carte imprimée avant le §208
    public void Le_numero_se_retrouve_avec_ou_sans_tirets(string saisie) =>
        Assert.Equal(CodeVerificationCarte.NormaliserNumero("WZF-2026-0001-26-1"), CodeVerificationCarte.NormaliserNumero(saisie));

    [Fact]
    public void Le_numero_tape_a_la_main_se_compare_sans_espaces_ni_points() =>
        Assert.Equal(CodeVerificationCarte.NormaliserNumero("CSB-0142 · 26 · 1"), CodeVerificationCarte.NormaliserNumero("csb-0142.26.1"));

    [Fact]
    public void Le_code_saisi_a_la_main_est_normalise_et_compare_sans_fuite_de_temps()
    {
        var code = CodeVerificationCarte.Calculer(Cle, Numero);
        var saisi = $" {code[..4].ToLowerInvariant()} - {code[4..]} ";

        Assert.True(CodeVerificationCarte.Verifier(Cle, Numero, saisi));
        Assert.False(CodeVerificationCarte.Verifier(Cle, Numero, "ABCDEFGH"));
    }

    [Fact]
    public void Un_nouvel_etablissement_recoit_une_cle_aleatoire_de_32_octets()
    {
        var a = new Etablissement(Guid.NewGuid(), "Complexe Scolaire Babari", Domain.Enums.Secteur.Prive);
        var b = new Etablissement(Guid.NewGuid(), "Lycée Issa Korombé", Domain.Enums.Secteur.Public);

        Assert.Matches("^[0-9a-f]{64}$", a.CleVerificationCarte);
        Assert.NotEqual(a.CleVerificationCarte, b.CleVerificationCarte);
    }

    [Fact]
    public void Une_cle_existante_n_est_jamais_remplacee()
    {
        var etablissement = new Etablissement(Guid.NewGuid(), "Complexe Scolaire Babari", Domain.Enums.Secteur.Prive);
        var cle = etablissement.CleVerificationCarte;

        Assert.False(etablissement.AttribuerCleVerificationCarte(DateTime.UtcNow));
        Assert.Equal(cle, etablissement.CleVerificationCarte);
    }

    [Fact]
    public void Un_etablissement_sans_cle_en_recoit_une()
    {
        var etablissement = new Etablissement(Guid.NewGuid(), "Complexe Scolaire Babari", Domain.Enums.Secteur.Prive);
        typeof(Etablissement).GetProperty(nameof(Etablissement.CleVerificationCarte))!.SetValue(etablissement, null);

        Assert.True(etablissement.AttribuerCleVerificationCarte(DateTime.UtcNow));
        Assert.Matches("^[0-9a-f]{64}$", etablissement.CleVerificationCarte);
    }

    // ---------- Code court et lien (RAPPORT.md §231) ----------

    [Fact]
    public void L_alphabet_du_code_court_n_a_ni_0_ni_O_ni_1_ni_I_ni_L()
    {
        Assert.Equal(31, CodeVerificationCarte.AlphabetCode.Distinct().Count());
        Assert.All("0O1IL", c => Assert.DoesNotContain(c, CodeVerificationCarte.AlphabetCode));
        Assert.All(Enumerable.Range(0, 200).Select(_ => CodeVerificationCarte.NouveauCode()),
            code => Assert.True(CodeVerificationCarte.EstCode(code, 8)));
        Assert.True(CodeVerificationCarte.EstCode(CodeVerificationCarte.NouveauCode(4), 4));
    }

    [Fact]
    public void Le_code_d_une_carte_vient_de_la_cle_de_l_ecole_et_change_avec_le_rang()
    {
        var eleve = Guid.NewGuid();
        var annee = Guid.NewGuid();
        var code = CodeVerificationCarte.CodeCarte(Cle, eleve, annee, 1);

        Assert.True(CodeVerificationCarte.EstCode(code, 8));
        Assert.Equal(code, CodeVerificationCarte.CodeCarte(Cle, eleve, annee, 1)); // l'aperçu et l'émission tombent sur le même code
        Assert.NotEqual(code, CodeVerificationCarte.CodeCarte(Cle, eleve, annee, 2)); // carte remplacée : nouveau code
        Assert.NotEqual(code, CodeVerificationCarte.CodeCarte(Cle.Replace("1f", "20"), eleve, annee, 1)); // imprévisible sans la clé
        Assert.NotEqual(code, CodeVerificationCarte.CodeCarte(Cle, Guid.NewGuid(), annee, 1));
    }

    [Fact]
    public void Le_lien_tient_en_51_caracteres_du_mode_alphanumerique_du_QR_et_se_relit()
    {
        var lien = CodeVerificationCarte.Lien("B7Q4", "K7M2QX9P");

        Assert.Equal("HTTPS://VERIFICATION.GENIESOFTE.COM/C/B7Q4/K7M2QX9P", lien);
        Assert.Equal(51, lien.Length);
        Assert.Matches(@"^[0-9A-Z $%*+\-./:]+$", lien); // l'alphabet alphanumérique du QR : 29 × 29 modules en correction M
        Assert.Equal(("B7Q4", "K7M2QX9P"), CodeVerificationCarte.LireLien(lien));
        Assert.Equal(("B7Q4", "K7M2QX9P"), CodeVerificationCarte.LireLien(" https://verification.geniesofte.com/c/b7q4/k7m2qx9p/\r\n"));
        Assert.Equal(("B7Q4", "K7M2QX9P"), CodeVerificationCarte.LireLien("http://verification.geniesofte.com/C/B7Q4/K7M2QX9P"));
    }

    [Theory]
    [InlineData("HTTPS://EXEMPLE.COM/C/B7Q4/K7M2QX9P")]
    [InlineData("HTTPS://VERIFICATION.GENIESOFTE.COM/C/B7Q4")]
    [InlineData("HTTPS://VERIFICATION.GENIESOFTE.COM/C/B7Q0/K7M2QX9P")]
    [InlineData("HTTPS://VERIFICATION.GENIESOFTE.COM/C/B7Q4/K7M2QX9")]
    [InlineData("HTTPS://VERIFICATION.GENIESOFTE.COM/C/B7Q4/K7M2QX9P/X")]
    [InlineData("FTP://VERIFICATION.GENIESOFTE.COM/C/B7Q4/K7M2QX9P")]
    [InlineData("K7M2QX9P")]
    public void Ce_qui_n_est_pas_un_lien_de_carte_n_est_pas_lu(string saisie) => Assert.Null(CodeVerificationCarte.LireLien(saisie));

    [Theory]
    [InlineData("k7m2-qx9p", "K7M2QX9P")]
    [InlineData(" K7M2 QX9P ", "K7M2QX9P")]
    [InlineData("K7M2QX9P", "K7M2QX9P")]
    [InlineData("K7M0QX9P", null)]
    [InlineData("K7M2QX9", null)]
    [InlineData("", null)]
    public void Le_code_se_tape_en_minuscules_avec_ou_sans_tiret(string saisie, string? attendu) =>
        Assert.Equal(attendu, CodeVerificationCarte.LireCode(saisie));

    [Theory]
    [InlineData("K7M0-QX9P", 4)]
    [InlineData("k7l2qx9p", 3)]
    [InlineData("O7M2QX9P", 1)]
    [InlineData("K7M2QX9P", 0)]
    public void Le_premier_signe_interdit_est_situe(string saisie, int place) =>
        Assert.Equal(place, CodeVerificationCarte.PremierSigneInterdit(saisie));

    [Fact]
    public void Le_code_d_une_ecole_ne_s_attribue_qu_une_fois_et_reste_bien_forme()
    {
        var etablissement = new Etablissement(Guid.NewGuid(), "Complexe Scolaire Babari", Domain.Enums.Secteur.Prive);

        Assert.Null(etablissement.CodeEcoleCarte);
        Assert.Throws<GenieSoft.Domain.Exceptions.DomainException>(() => etablissement.AttribuerCodeEcoleCarte("B7Q0", DateTime.UtcNow));
        Assert.True(etablissement.AttribuerCodeEcoleCarte("B7Q4", DateTime.UtcNow));
        Assert.False(etablissement.AttribuerCodeEcoleCarte("K7M2", DateTime.UtcNow)); // imprimé dans les QR : jamais remplacé
        Assert.Equal("B7Q4", etablissement.CodeEcoleCarte);
    }
}
