using System.Diagnostics;
using System.Security.Cryptography;
using GenieSoft.MiseAJour;
using Xunit;

namespace GenieSoft.MiseAJour.Service.Tests;

/// <summary>Audit S2 : seule une version signée par la clé privée GenieSoft passe ; version ou empreinte changée = refus.</summary>
public class SignatureMiseAJourTests
{
    private const string Empreinte = "3a7bd3e2360a3d29eea436fcfb7e44c735d117c42d1c1835420b6b9942dd4f1b";

    private static (string Publique, ECDsa Privee) NouvelleCle()
    {
        var cle = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        return (Convert.ToBase64String(cle.ExportSubjectPublicKeyInfo()), cle);
    }

    private static string Signer(ECDsa cle, string version, string empreinte) =>
        Convert.ToBase64String(cle.SignData(SignatureMiseAJour.Message(version, empreinte), HashAlgorithmName.SHA256));

    [Fact]
    public void Une_version_signee_par_GenieSoft_est_acceptee()
    {
        var (publique, privee) = NouvelleCle();
        using var _ = privee;
        var signature = Signer(privee, "1.5.0", Empreinte);

        Assert.True(SignatureMiseAJour.Verifier("1.5.0", Empreinte, signature, publique));
        Assert.True(SignatureMiseAJour.Verifier("1.5.0", Empreinte.ToUpperInvariant(), signature, publique)); // casse de l'empreinte indifférente
    }

    [Fact]
    public void Changer_la_version_ou_l_empreinte_casse_la_signature()
    {
        var (publique, privee) = NouvelleCle();
        using var _ = privee;
        var signature = Signer(privee, "1.5.0", Empreinte);

        Assert.False(SignatureMiseAJour.Verifier("1.6.0", Empreinte, signature, publique));
        Assert.False(SignatureMiseAJour.Verifier("1.5.0", "00" + Empreinte[2..], signature, publique));
    }

    [Fact]
    public void Une_autre_cle_meme_valide_est_refusee()
    {
        var (publique, privee) = NouvelleCle();
        var (_, pirate) = NouvelleCle();
        using var a = privee;
        using var b = pirate;

        Assert.False(SignatureMiseAJour.Verifier("1.5.0", Empreinte, Signer(pirate, "1.5.0", Empreinte), publique));
    }

    [Theory]
    [InlineData("")]
    [InlineData("pas-du-base64")]
    [InlineData("AAAA")]
    public void Signature_absente_ou_illisible_refusee_sans_exception(string signature)
    {
        var (publique, privee) = NouvelleCle();
        using var _ = privee;
        Assert.False(SignatureMiseAJour.Verifier("1.5.0", Empreinte, signature, publique));
    }

    [Fact]
    public void Sans_cle_publique_configuree_rien_ne_passe()
    {
        var (_, privee) = NouvelleCle();
        using var _p = privee;
        Assert.False(SignatureMiseAJour.Verifier("1.5.0", Empreinte, Signer(privee, "1.5.0", Empreinte), ""));
    }

    /// <summary>Même chaîne que la production : clé créée par openssl (chiffrée), importée comme le fait construire-installeur.ps1.</summary>
    [Fact]
    public void Une_cle_openssl_chiffree_signe_comme_le_script_de_construction()
    {
        var dossier = Directory.CreateTempSubdirectory("cle-maj-").FullName;
        var pem = Path.Combine(dossier, "cle.pem");
        try
        {
            var openssl = Process.Start(new ProcessStartInfo("openssl",
                $"genpkey -algorithm EC -pkeyopt ec_paramgen_curve:P-256 -aes-256-cbc -pass pass:phrase-de-test -out \"{pem}\"")
                { RedirectStandardError = true });
            if (openssl is null) return; // openssl absent de la machine de test : la vérification .NET reste couverte ci-dessus
            openssl.WaitForExit();
            Assert.Equal(0, openssl.ExitCode);

            using var cle = ECDsa.Create();
            cle.ImportFromEncryptedPem(File.ReadAllText(pem), "phrase-de-test");
            var publique = Convert.ToBase64String(cle.ExportSubjectPublicKeyInfo());

            Assert.True(SignatureMiseAJour.Verifier("2.0.0", Empreinte, Signer(cle, "2.0.0", Empreinte), publique));
        }
        finally
        {
            Directory.Delete(dossier, recursive: true);
        }
    }
}
