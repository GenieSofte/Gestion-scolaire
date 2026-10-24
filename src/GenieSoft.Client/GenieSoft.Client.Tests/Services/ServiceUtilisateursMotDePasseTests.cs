using System;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Services;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

/// <summary>Changer son mot de passe révoque, côté serveur, tous les jetons déjà émis — y compris celui de la session en cours. Le poste
/// doit donc reprendre le jeton renvoyé, sans quoi tout appel suivant (synchronisation comprise) échouerait en « session expirée ».</summary>
[Collection("État applicatif statique séquentiel")]
public class ServiceUtilisateursMotDePasseTests : IDisposable
{
    public ServiceUtilisateursMotDePasseTests() => SessionUtilisateur.Fermer();

    public void Dispose()
    {
        SessionUtilisateur.Fermer();
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
    }

    [Fact]
    public async Task Changer_son_mot_de_passe_remplace_le_jeton_de_la_session_par_celui_renvoye()
    {
        using var serveur = new FauxServeurHttp(200, "application/json", "{\"token\":\"jeton-apres-changement\"}");
        ConfigurationClient.DefinirPourLesTests(new ConfigurationClient { ApiBaseUrl = serveur.Url, EtablissementId = Guid.NewGuid() });
        SessionUtilisateur.Ouvrir("jeton-avant-changement", Guid.NewGuid(), "Aminata Souleymane", [], doitChangerMotDePasse: true);

        await new ServiceUtilisateurs().ChangerMonMotDePasseAsync(
            new ChangerMotDePasseApiRequest("AncienMotDePasse-1", "NouveauMotDePasse-2"), TestContext.Current.CancellationToken);

        Assert.Equal("jeton-apres-changement", SessionUtilisateur.Jeton);
        Assert.False(SessionUtilisateur.DoitChangerMotDePasse);
    }
}
