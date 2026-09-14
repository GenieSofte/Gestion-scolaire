using GenieSoft.Domain.Entities;
using GenieSoft.Infrastructure.Security;
using Microsoft.Extensions.Options;
using System.IdentityModel.Tokens.Jwt;
using Xunit;

namespace GenieSoft.Infrastructure.Tests.Security;

public class JwtTokenGeneratorTests
{
    private static JwtTokenGenerator CreerGenerateur() => new(Options.Create(new JwtOptions
    {
        CleSecrete = "cle-de-test-suffisamment-longue-pour-hmac-sha256-0123456789",
        Emetteur = "GenieSoft.Api.Tests",
        Audience = "GenieSoft.Tests",
        DureeValiditeHeures = 8
    }));

    [Fact]
    public void GenererToken_produit_un_jeton_contenant_lidentifiant_utilisateur_et_letablissement()
    {
        var generateur = CreerGenerateur();
        var utilisateur = new Utilisateur(Guid.NewGuid(), "a.souley", "hash", "Aminata Souleymane");

        var token = generateur.GenererToken(utilisateur, new[] { "utilisateur.consulter" });
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);

        Assert.Equal(utilisateur.Id.ToString(), jwt.Subject);
        Assert.Contains(jwt.Claims, c => c.Type == "etablissement_id" && c.Value == utilisateur.EtablissementId.ToString());
        Assert.Contains(jwt.Claims, c => c.Type == "permission" && c.Value == "utilisateur.consulter");
    }
}
