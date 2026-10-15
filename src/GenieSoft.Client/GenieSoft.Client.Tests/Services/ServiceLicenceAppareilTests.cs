using System.Net;
using System.Net.Sockets;
using System.Text;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Services;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

/// <summary>Le service de licence doit transmettre le CODE de la réponse en échec (RAPPORT.md §98) : c'est lui qui permet à l'écran de
/// distinguer « le serveur a répondu par une erreur » d'une panne de réseau. Un vrai serveur HTTP local répond ce que l'on veut,
/// sans mock de HttpClient (même patron que ServiceAuthentificationTests).</summary>
[Collection("État applicatif statique séquentiel")]
public class ServiceLicenceAppareilTests : IDisposable
{
    private sealed class FauxServeur : IDisposable
    {
        private readonly HttpListener _ecouteur = new();
        private readonly CancellationTokenSource _arret = new();

        public string Url { get; }

        public string? MethodeRecue { get; private set; }

        public string? CheminRecu { get; private set; }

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
                        MethodeRecue = contexte.Request.HttpMethod;
                        CheminRecu = contexte.Request.Url?.AbsolutePath;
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

    public ServiceLicenceAppareilTests() => SessionUtilisateur.Fermer();

    public void Dispose()
    {
        SessionUtilisateur.Fermer();
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
    }

    private static ServiceLicenceAppareil CreerServicePointantSur(string url)
    {
        ConfigurationClient.DefinirPourLesTests(new ConfigurationClient { ApiBaseUrl = url, EtablissementId = Guid.NewGuid() });
        return new ServiceLicenceAppareil();
    }

    private static async Task<(AppelApiEchoueException Exception, FauxServeur Serveur)> EnregistrerEnEchecAsync(int statut, string typeContenu, string corps)
    {
        var serveur = new FauxServeur(statut, typeContenu, corps);
        var service = CreerServicePointantSur(serveur.Url);
        try
        {
            var exception = await Assert.ThrowsAsync<AppelApiEchoueException>(() => service.EnregistrerContactEtObtenirStatutAsync(
                Guid.NewGuid(), "Poste de test", "Desktop", "empreinte-de-test", TestContext.Current.CancellationToken));
            return (exception, serveur);
        }
        finally
        {
            serveur.Dispose();
        }
    }

    [Fact]
    public async Task Une_erreur_500_du_serveur_est_signalee_avec_son_code()
    {
        var (exception, serveur) = await EnregistrerEnEchecAsync(500, "application/json", "{\"erreur\":\"Une erreur interne est survenue.\"}");

        Assert.Equal(500, exception.CodeHttp);
        Assert.Equal("POST", serveur.MethodeRecue);
        Assert.Equal("/api/appareils/licence", serveur.CheminRecu);
    }

    [Fact]
    public async Task Une_page_HTML_d_hebergeur_503_est_signalee_avec_son_code_sans_fuite_du_HTML()
    {
        var (exception, _) = await EnregistrerEnEchecAsync(503, "text/html", "<!DOCTYPE html><html><body>Service Unavailable</body></html>");

        Assert.Equal(503, exception.CodeHttp);
        Assert.DoesNotContain("<html", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Une_route_absente_404_est_signalee_avec_son_code()
    {
        var (exception, _) = await EnregistrerEnEchecAsync(404, "text/plain", string.Empty);

        Assert.Equal(404, exception.CodeHttp);
    }

    [Fact]
    public async Task Un_401_au_corps_vide_est_signale_avec_son_code()
    {
        var (exception, _) = await EnregistrerEnEchecAsync(401, "text/plain", string.Empty);

        Assert.Equal(401, exception.CodeHttp);
    }
}
