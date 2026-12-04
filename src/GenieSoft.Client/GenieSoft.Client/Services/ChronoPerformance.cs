using System;
using System.IO;
using System.Diagnostics;
using Avalonia.Threading;

namespace GenieSoft.Client.Services;

/// <summary>Travail 11b : mesure le démarrage et l'ouverture de chaque écran (jusqu'au premier rendu), dans "performance.log"
/// du dossier local. Aucune donnée personnelle : seulement un nom d'écran et une durée. Le fichier est borné.</summary>
public static class ChronoPerformance
{
    private const long TailleMaxOctets = 256 * 1024;
    private static readonly Stopwatch DepuisLancement = Stopwatch.StartNew();

    /// <summary>À appeler le plus tôt possible (Main) : le chrono du démarrage part du chargement de cette classe.</summary>
    public static void Demarrer() => _ = DepuisLancement.IsRunning;

    /// <summary>Note le temps écoulé depuis le lancement, une fois l'écran rendu.</summary>
    public static void NoterDemarrage() =>
        Dispatcher.UIThread.Post(() => Ecrire("demarrage", DepuisLancement.ElapsedMilliseconds), DispatcherPriority.Background);

    /// <summary>Lance la mesure d'un écran ; elle s'arrête quand le rendu est fait.</summary>
    public static void MesurerEcran(string nom)
    {
        var chrono = Stopwatch.StartNew();
        Dispatcher.UIThread.Post(() => Ecrire("ecran " + nom, chrono.ElapsedMilliseconds), DispatcherPriority.Background);
    }

    private static void Ecrire(string quoi, long ms)
    {
        try
        {
            var chemin = Path.Combine(GenieSoft.Client.Data.DossierDonneesLocal.Resoudre(), "performance.log");
            if (File.Exists(chemin) && new FileInfo(chemin).Length > TailleMaxOctets) File.Delete(chemin);
            File.AppendAllText(chemin, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {quoi} {ms} ms{Environment.NewLine}");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // La mesure ne doit jamais gêner l'application.
        }
    }
}
