using GenieSoft.Infrastructure.Security;
using Xunit;

namespace GenieSoft.Infrastructure.Tests.Security;

public class PasswordHasherTests
{
    [Fact]
    public void Verifier_retourne_vrai_pour_le_mot_de_passe_correct()
    {
        var hasher = new PasswordHasher();
        var hash = hasher.Hacher("MotDePasseSolide123!");

        Assert.True(hasher.Verifier("MotDePasseSolide123!", hash));
    }

    [Fact]
    public void Verifier_retourne_faux_pour_un_mot_de_passe_incorrect()
    {
        var hasher = new PasswordHasher();
        var hash = hasher.Hacher("MotDePasseSolide123!");

        Assert.False(hasher.Verifier("AutreMotDePasse456!", hash));
    }

    [Fact]
    public void Hacher_ne_produit_jamais_le_mot_de_passe_en_clair_dans_le_hash()
    {
        var hasher = new PasswordHasher();
        var hash = hasher.Hacher("MotDePasseSolide123!");

        Assert.DoesNotContain("MotDePasseSolide123!", hash);
    }
}
