using System.Net;
using System.Net.Sockets;
using System.Text;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Services;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

/// <summary>Couvre <see cref="ServiceAuthentification"/> face à toutes les réponses possibles du serveur (RAPPORT.md §94,
/// incident 1) : une page HTML d'erreur d'hébergeur (502) faisait lever une <c>JsonException</c> non interceptée qui arrêtait
/// l'application au lieu d'afficher un message. Un vrai serveur HTTP local répond ce que l'on veut, sans mock de HttpClient.</summary>
[Collection("État applicatif statique séquentiel")]
public class ServiceAuthentificationTests : IDisposable
{
    private const string PageHtmlHebergeur = "<!DOCTYPE html><html><head><title>502</title></head><body>Bad Gateway</body></html>";

    private sealed class FauxServeur : IDisposable
    {
        private readonly HttpListener _ecouteur = new();
        private readonly CancellationTokenSource _arret = new();

        public string Url { get; }

        public FauxServeur(int statut, string typeContenu, string corps)
        {
            var sonde = new TcpListener(IPAddress.Loopback, 0);
            sonde.Start();
            var port = ((IPEndPoint)sonde.LocalEndpoint).Port;
            sonde.Stop();

            Url = $"http://localhost:{port}";
            _ecouteur.Prefixes.Add(Url + "/");
            _ecouteur.Start();

            _ = Task.Run(async () =>
            {
                while (!_arret.IsCancellationRequested)
                {
                    try
                    {
                        var contexte = await _ecouteur.GetContextAsync();
                        var octets = Encoding.UTF8.GetBytes(corps);
                        contexte.Response.StatusCode = statut;
                        contexte.Response.ContentType = typeContenu;
                        contexte.Response.ContentLength64 = octets.Length;
                        await contexte.Response.OutputStream.WriteAsync(octets);
                        contexte.Response.Close();
                    }
                    catch (Exception) when (_arret.IsCancellationRequested || !_ecouteur.IsListening)
                    {
                        return;
                    }
                }
            });
        }

        public void Dispose()
        {
            _arret.Cancel();
            _ecouteur.Close();
        }
    }

    public ServiceAuthentificationTests() => SessionUtilisateur.Fermer();

    public void Dispose()
    {
        SessionUtilisateur.Fermer();
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
    }

    private static ServiceAuthentification CreerServicePointantSur(string url)
    {
        ConfigurationClient.DefinirPourLesTests(new ConfigurationClient { ApiBaseUrl = url, EtablissementId = Guid.NewGuid() });
        return new ServiceAuthentification();
    }

    private static async Task<TException> ConnecterEnEchecAsync<TException>(int statut, string typeContenu, string corps) where TException : Exception
    {
        using var serveur = new FauxServeur(statut, typeContenu, corps);
        var service = CreerServicePointantSur(serveur.Url);
        return await Assert.ThrowsAsync<TException>(() => service.SeConnecterAsync("admin", "MotDePasse123!", TestContext.Current.CancellationToken));
    }

    // ---------- L'incident : le serveur répond autre chose que du JSON ----------

    [Fact]
    public async Task Une_page_HTML_d_erreur_502_n_arrete_plus_l_application_et_dit_que_le_serveur_est_indisponible()
    {
        var erreur = await ConnecterEnEchecAsync<ConnexionReseauIndisponibleException>(502, "text/html; charset=utf-8", PageHtmlHebergeur);

        Assert.Equal(ServiceAuthentification.MessageServeurIndisponible, erreur.Message);
        Assert.DoesNotContain("<", erreur.Message);
        Assert.DoesNotContain("Json", erreur.Message);
        Assert.False(SessionUtilisateur.EstConnecte);
    }

    [Theory]
    [InlineData(500)]
    [InlineData(503)]
    [InlineData(504)]
    public async Task Toute_erreur_serveur_5xx_est_traitee_comme_un_serveur_indisponible_meme_sans_corps(int statut)
    {
        var erreur = await ConnecterEnEchecAsync<ConnexionReseauIndisponibleException>(statut, "text/plain", string.Empty);

        Assert.Equal(ServiceAuthentification.MessageServeurIndisponible, erreur.Message);
    }

    [Fact]
    public async Task Un_succes_dont_le_corps_n_est_pas_du_JSON_est_traite_comme_un_serveur_indisponible()
    {
        var erreur = await ConnecterEnEchecAsync<ConnexionReseauIndisponibleException>(200, "text/html", "<html>Portail captif : connectez-vous au Wi-Fi</html>");

        Assert.Equal(ServiceAuthentification.MessageServeurIndisponible, erreur.Message);
        Assert.False(SessionUtilisateur.EstConnecte);
    }

    // ---------- Refus applicatifs (4xx) ----------

    [Fact]
    public async Task Un_refus_JSON_de_l_api_est_transmis_tel_quel()
    {
        var erreur = await ConnecterEnEchecAsync<ConnexionEchoueeException>(401, "application/json", "{\"erreur\":\"Identifiants invalides.\"}");

        Assert.IsNotType<ConnexionReseauIndisponibleException>(erreur);
        Assert.Equal("Identifiants invalides.", erreur.Message);
    }

    [Theory]
    [InlineData(401)]
    [InlineData(403)]
    [InlineData(400)]
    public async Task Un_refus_sans_corps_donne_un_message_generique_au_lieu_de_planter(int statut)
    {
        var erreur = await ConnecterEnEchecAsync<ConnexionEchoueeException>(statut, "text/plain", string.Empty);

        Assert.Equal("Connexion refusée par le serveur.", erreur.Message);
    }

    [Fact]
    public async Task Un_refus_dont_le_corps_est_du_HTML_donne_un_message_generique_au_lieu_de_planter()
    {
        var erreur = await ConnecterEnEchecAsync<ConnexionEchoueeException>(400, "text/html", PageHtmlHebergeur);

        Assert.Equal("Connexion refusée par le serveur.", erreur.Message);
    }

    [Fact]
    public async Task Une_limitation_de_debit_429_explique_qu_il_faut_patienter_meme_sans_corps()
    {
        var erreur = await ConnecterEnEchecAsync<ConnexionEchoueeException>(429, "text/plain", string.Empty);

        Assert.Equal(ServiceAuthentification.MessageTropDeTentatives, erreur.Message);
        Assert.IsNotType<ConnexionReseauIndisponibleException>(erreur);
    }

    [Fact]
    public async Task Un_etablissement_suspendu_reste_reconnu_par_son_exception_dediee()
    {
        // Comportement ajouté par la fonctionnalité de suspension d'établissement : il ne doit pas régresser.
        var erreur = await ConnecterEnEchecAsync<EtablissementSuspenduException>(403, "application/json",
            "{\"erreur\":\"Établissement suspendu : contactez votre fournisseur.\"}");

        Assert.StartsWith("Établissement suspendu", erreur.Message);
    }

    [Fact]
    public async Task Un_message_d_erreur_vide_dans_le_JSON_retombe_sur_le_message_generique()
    {
        var erreur = await ConnecterEnEchecAsync<ConnexionEchoueeException>(401, "application/json", "{\"erreur\":\"\"}");

        Assert.Equal("Connexion refusée par le serveur.", erreur.Message);
    }

    // ---------- Succès ----------

    [Fact]
    public async Task Une_connexion_reussie_ouvre_la_session_avec_le_jeton_et_les_permissions()
    {
        var utilisateurId = Guid.NewGuid();
        using var serveur = new FauxServeur(200, "application/json",
            $"{{\"token\":\"jeton-test\",\"utilisateurId\":\"{utilisateurId}\",\"nomComplet\":\"Admin Test\",\"permissions\":[\"eleve.creer\"],\"doitChangerMotDePasse\":false,\"roleNom\":\"Administrateur\"}}");
        var service = CreerServicePointantSur(serveur.Url);

        await service.SeConnecterAsync("admin", "MotDePasse123!", TestContext.Current.CancellationToken);

        Assert.True(SessionUtilisateur.EstConnecte);
        Assert.Equal("jeton-test", SessionUtilisateur.Jeton);
        Assert.Equal(utilisateurId, SessionUtilisateur.UtilisateurId);
        Assert.Equal("Admin Test", SessionUtilisateur.NomComplet);
        Assert.Equal("Administrateur", SessionUtilisateur.RoleAffiche);
        Assert.Contains("eleve.creer", SessionUtilisateur.Permissions);
    }

    // ---------- Annulation ----------

    [Fact]
    public async Task Une_annulation_demandee_par_l_appelant_n_est_pas_prise_pour_un_serveur_trop_lent()
    {
        using var serveur = new FauxServeur(200, "application/json", "{}");
        var service = CreerServicePointantSur(serveur.Url);
        using var annulation = new CancellationTokenSource();
        await annulation.CancelAsync();

        var erreur = await Record.ExceptionAsync(() => service.SeConnecterAsync("admin", "x", annulation.Token));

        Assert.IsAssignableFrom<OperationCanceledException>(erreur);
        Assert.IsNotType<ConnexionReseauIndisponibleException>(erreur);
    }
}
