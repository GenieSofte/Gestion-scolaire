using GenieSoft.Client.Data;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class JwtHelperTests
{
    /// <summary>Jeton JWT minimal, valide en forme, dont le payload est
    /// {"exp": 1999999999} (base64url sans padding : "eyJleHAiOjE5OTk5OTk5OTl9").
    /// L'en-tête et la signature sont des valeurs quelconques : ExtraireExpiration
    /// ne les lit jamais et ne vérifie pas la signature (ce n'est pas son rôle —
    /// la signature est déjà vérifiée côté serveur avant émission ; côté client,
    /// ce jeton ne fait jamais qu'un aller-retour vers le même serveur qui l'a émis).</summary>
    private const string JetonAvecExpirationConnue =
        "en-tete.eyJleHAiOjE5OTk5OTk5OTl9.signature";

    [Fact]
    public void ExtraireExpiration_lit_la_claim_exp_en_UTC()
    {
        var expiration = JwtHelper.ExtraireExpiration(JetonAvecExpirationConnue);

        Assert.Equal(new DateTime(2033, 5, 18, 3, 33, 19, DateTimeKind.Utc), expiration);
    }

    [Fact]
    public void ExtraireExpiration_leve_une_exception_pour_un_jeton_mal_forme()
    {
        Assert.Throws<ArgumentException>(() => JwtHelper.ExtraireExpiration("pasunjwt"));
    }
}
