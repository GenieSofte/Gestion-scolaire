using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Tests.Services;

/// <summary>Vrai serveur HTTP local qui renvoie toujours la même réponse — ou une suite de réponses, la dernière se répétant (un hébergeur
/// qui se réveille : 503, 503, puis 200) : teste un service du poste sans simuler HttpClient.</summary>
internal sealed class FauxServeurHttp : IDisposable
{
    private readonly HttpListener _ecouteur = new();
    private readonly CancellationTokenSource _arret = new();

    public string Url { get; }

    /// <summary>Nombre de requêtes reçues.</summary>
    public int Requetes => _requetes;

    private int _requetes;

    public FauxServeurHttp(int statut, string typeContenu, string corps) : this((statut, typeContenu, corps))
    {
    }

    public FauxServeurHttp(params (int Statut, string TypeContenu, string Corps)[] reponses)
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
                    var (statut, typeContenu, corps) = reponses[Math.Min(Interlocked.Increment(ref _requetes) - 1, reponses.Length - 1)];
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
