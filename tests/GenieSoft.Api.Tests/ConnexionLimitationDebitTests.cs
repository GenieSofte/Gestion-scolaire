using System.Net;
using System.Net.Http.Json;
using GenieSoft.Application.Utilisateurs.Commands.AuthentifierUtilisateur;
using GenieSoft.Domain.Regles;
using Xunit;

namespace GenieSoft.Api.Tests;

/// <summary>Limite d'essais de connexion PAR ADRESSE IP : le verrouillage par compte ne voit pas quelqu'un qui essaie un mot de passe
/// sur des dizaines de comptes différents. Même fabrique à limites basses que l'amorçage (plafond de connexion à 3 dans cette fabrique).</summary>
[Collection("AmorcageLimitationDebit")]
public class ConnexionLimitationDebitTests
{
    private readonly AmorcageLimitationDebitFactory _fabrique;

    public ConnexionLimitationDebitTests(AmorcageLimitationDebitFactory fabrique) => _fabrique = fabrique;

    [Fact]
    public async Task Au_dela_du_plafond_la_connexion_est_refusee_429_et_avant_le_message_est_le_meme_pour_tout_echec()
    {
        var client = _fabrique.CreateClient();
        var etablissementId = Guid.NewGuid();

        for (var i = 0; i < 3; i++)
        {
            var reponse = await client.PostAsJsonAsync("/api/auth/login", new AuthentifierUtilisateurCommand($"inconnu{i}", "un-mot-de-passe-quelconque", etablissementId));
            Assert.Equal(HttpStatusCode.Unauthorized, reponse.StatusCode);
            var corps = await reponse.Content.ReadFromJsonAsync<Dictionary<string, object>>();
            Assert.Contains(corps!.Values, v => v?.ToString() == PolitiqueConnexion.MessageIdentifiantsInvalides);
        }

        var quatrieme = await client.PostAsJsonAsync("/api/auth/login", new AuthentifierUtilisateurCommand("inconnu3", "un-mot-de-passe-quelconque", etablissementId));
        Assert.Equal(HttpStatusCode.TooManyRequests, quatrieme.StatusCode);
    }
}
