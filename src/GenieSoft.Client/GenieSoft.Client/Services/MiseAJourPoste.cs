using System;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Net.Http;
using System.Net.Http.Json;
using System.Reflection;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;

namespace GenieSoft.Client.Services;

/// <summary>Annonce reçue du serveur (GET api/version-poste).</summary>
public sealed record AnnonceVersionPoste(string Derniere, string Minimale, string Adresse, string Empreinte, string Nouveautes, string Signature = "");

/// <summary>Une nouvelle version téléchargée et vérifiée, prête à installer.</summary>
public sealed record MiseAJourPrete(string Version, string Chemin, string Nouveautes, string Empreinte = "", string Signature = "");

/// <summary>Travail 14b : le poste cherche seul une nouvelle version (au démarrage puis toutes les 6 h, seulement avec du réseau),
/// la télécharge en arrière-plan, vérifie son empreinte SHA-256 (un fichier qui ne correspond pas est supprimé, jamais lancé),
/// puis la PROPOSE : installer maintenant (après avoir envoyé les saisies en attente) ou à la fermeture. Jamais imposée.
/// Travail 14c : si le service de mise à jour est installé, c'est lui qui installe, sans demander de mot de passe administrateur.</summary>
public static class MiseAJourPoste
{
    public static readonly TimeSpan Intervalle = TimeSpan.FromHours(6);
    public const string NomCanalService = "GenieSoftMiseAJour";

    public static MiseAJourPrete? Prete { get; private set; }
    public static bool InstallerALaFermeture { get; private set; }

    /// <summary>Message vert affiché une fois après une mise à jour (« GénieSchool est à jour (1.4.0). Nouveautés : … »).</summary>
    public static string? MessageAJour { get; private set; }
    public static event Action? Changee;

    public const string MessageSignatureRefusee =
        "Une mise à jour proposée ne provient pas de GenieSoft : elle n'a pas été installée. Contactez l'administrateur.";

    /// <summary>Audit S2 : posé quand une annonce de version n'a pas une signature GenieSoft valide.</summary>
    public static string? AnomalieSignature { get; private set; }

    public static string VersionActuelle { get; } = Normaliser(
        (Assembly.GetEntryAssembly() ?? typeof(MiseAJourPoste).Assembly).GetName().Version?.ToString() ?? "0.0.0");

    private static string Normaliser(string v) => Version.TryParse(v, out var x) ? new Version(x.Major, x.Minor, Math.Max(0, x.Build)).ToString() : v;

    public static bool EstPlusRecente(string? annoncee, string actuelle) =>
        Version.TryParse(annoncee, out var a) && Version.TryParse(actuelle, out var b) && a > b;

    public static bool EmpreinteCorrespond(string chemin, string? attendue)
    {
        if (string.IsNullOrWhiteSpace(attendue) || !File.Exists(chemin)) return false;
        using var flux = File.OpenRead(chemin);
        return Convert.ToHexString(SHA256.HashData(flux)).Equals(attendue.Trim(), StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Seules les adresses HTTPS sont acceptées pour télécharger un installateur.</summary>
    public static bool AdresseAcceptable(string? adresse) =>
        Uri.TryCreate(adresse, UriKind.Absolute, out var u) && u.Scheme == Uri.UriSchemeHttps;

    private static int _demarre;

    /// <summary>À appeler une fois au démarrage (application de bureau seulement).</summary>
    public static void DemarrerSurveillance()
    {
        if (Interlocked.Exchange(ref _demarre, 1) == 1) return;
        NoterLancement();
        _ = Task.Run(async () =>
        {
            while (true)
            {
                try { await VerifierAsync(CancellationToken.None); }
                catch (Exception) { /* hors ligne ou serveur absent : on réessaiera au prochain tour, sans message */ }
                await Task.Delay(Intervalle);
            }
        });
    }

    /// <summary>Après une mise à jour : la version a changé depuis le dernier lancement → bulle verte une fois.</summary>
    private static void NoterLancement()
    {
        try
        {
            var prefs = PreferencesLocales.Charger();
            if (prefs.DerniereVersionLancee is { } precedente && precedente != VersionActuelle)
                MessageAJour = $"GénieSchool est à jour ({VersionActuelle}).";
            if (prefs.DerniereVersionLancee != VersionActuelle)
                (prefs with { DerniereVersionLancee = VersionActuelle }).Enregistrer();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    public static void FermerMessageAJour()
    {
        MessageAJour = null;
        Changee?.Invoke();
    }

    public static async Task VerifierAsync(CancellationToken ct)
    {
        if (Prete is not null) return;
        using var client = new HttpClient { BaseAddress = new Uri(ConfigurationClient.Actuelle.ApiBaseUrl), Timeout = TimeSpan.FromMinutes(10) };
        using var reponse = await client.GetAsync("api/version-poste", ct);
        if (!reponse.IsSuccessStatusCode || reponse.StatusCode == System.Net.HttpStatusCode.NoContent) return;
        var annonce = await reponse.Content.ReadFromJsonAsync<AnnonceVersionPoste>(ct);
        if (annonce is null || !EstPlusRecente(annonce.Derniere, VersionActuelle) || !AdresseAcceptable(annonce.Adresse)) return;
        // Audit S2/S5 : signée par GenieSoft, sinon rien n'est téléchargé (un serveur piraté ne peut pas produire cette signature).
        if (!GenieSoft.MiseAJour.SignatureMiseAJour.Verifier(annonce.Derniere, annonce.Empreinte, annonce.Signature))
        {
            AnomalieSignature = MessageSignatureRefusee;
            Changee?.Invoke();
            return;
        }

        var dossier = Path.Combine(DossierDonneesLocal.Resoudre(), "mises-a-jour");
        Directory.CreateDirectory(dossier);
        var chemin = Path.Combine(dossier, $"GenieSchool-Installation-{annonce.Derniere}.exe");
        if (!EmpreinteCorrespond(chemin, annonce.Empreinte))
        {
            var partiel = chemin + ".partiel";
            await using (var source = await client.GetStreamAsync(annonce.Adresse, ct))
            await using (var cible = File.Create(partiel))
                await source.CopyToAsync(cible, ct);
            if (!EmpreinteCorrespond(partiel, annonce.Empreinte))
            {
                File.Delete(partiel); // fichier abîmé ou piégé : jamais lancé
                return;
            }
            File.Move(partiel, chemin, overwrite: true);
        }

        Prete = new MiseAJourPrete(annonce.Derniere, chemin, annonce.Nouveautes, annonce.Empreinte, annonce.Signature);
        Changee?.Invoke();
    }

    /// <summary>« À la fermeture » : l'installation partira quand l'utilisateur quittera le logiciel.</summary>
    public static void ProgrammerALaFermeture()
    {
        InstallerALaFermeture = Prete is not null;
        Changee?.Invoke();
    }

    /// <summary>Envoie d'abord les saisies en attente, puis lance l'installation silencieuse qui rouvre le logiciel.
    /// Renvoie un message d'échec, ou null si l'installation est partie (l'appelant ferme alors l'application).</summary>
    public static async Task<string?> InstallerMaintenantAsync(Func<CancellationToken, Task> synchroniser, CancellationToken ct)
    {
        if (Prete is not { } maj) return "Aucune mise à jour n'est prête.";
        try { await synchroniser(ct); }
        catch (Exception) { /* hors ligne : les saisies restent gardées sur le poste et partiront après la mise à jour */ }
        return Lancer(maj, relancer: true) ? null : "La mise à jour n'a pas pu démarrer. Vos données sont intactes ; réessayez ou contactez l'administrateur.";
    }

    /// <summary>Appelé à la fermeture du logiciel si l'utilisateur l'a choisi.</summary>
    public static void InstallerSiProgramme()
    {
        if (InstallerALaFermeture && Prete is { } maj) Lancer(maj, relancer: false);
    }

    private static bool Lancer(MiseAJourPrete maj, bool relancer)
    {
        if (!OperatingSystem.IsWindows() || !File.Exists(maj.Chemin)) return false;
        // Audit S5 : le fichier du dossier utilisateur a pu être remplacé depuis le téléchargement : on revérifie tout avant de le lancer.
        if (!EmpreinteCorrespond(maj.Chemin, maj.Empreinte) || !GenieSoft.MiseAJour.SignatureMiseAJour.Verifier(maj.Version, maj.Empreinte, maj.Signature))
            return false;
        // Travail 14c : le service (s'il est installé) revérifie lui-même l'empreinte et la signature, puis installe sans mot de passe.
        if (DemanderAuService(maj.Chemin, relancer)) return true;
        try
        {
            Process.Start(new ProcessStartInfo(maj.Chemin, "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART" + (relancer ? " /RELANCER" : ""))
            {
                UseShellExecute = true, // demande l'élévation (UAC) si nécessaire
            });
            return true;
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            return false; // élévation refusée
        }
    }

    private static bool DemanderAuService(string chemin, bool relancer)
    {
        try
        {
            using var canal = new NamedPipeClientStream(".", NomCanalService, PipeDirection.InOut);
            canal.Connect(500);
            using var ecrivain = new StreamWriter(canal) { AutoFlush = true };
            using var lecteur = new StreamReader(canal);
            ecrivain.WriteLine((relancer ? "RELANCER|" : "SIMPLE|") + chemin);
            return lecteur.ReadLine() == "OK";
        }
        catch (Exception ex) when (ex is TimeoutException or IOException or UnauthorizedAccessException)
        {
            return false; // pas de service : installation classique
        }
    }
}
