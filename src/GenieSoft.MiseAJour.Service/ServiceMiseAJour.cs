using System.Diagnostics;
using System.IO.Pipes;
using System.Net.Http.Json;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text.Json;

namespace GenieSoft.MiseAJour.Service;

/// <summary>Travail 14c : écoute le logiciel (canal nommé « GenieSoftMiseAJour »). Pour chaque demande, il ne fait confiance à rien de
/// ce que le poste envoie : il copie le fichier dans un dossier que seul lui peut écrire, revérifie l'empreinte annoncée par le
/// serveur, la version (jamais un retour arrière) et la signature Authenticode, puis lance l'installation silencieuse.</summary>
[SupportedOSPlatform("windows")]
public sealed class ServiceMiseAJour(ILogger<ServiceMiseAJour> journal) : BackgroundService
{
    private const string NomCanal = "GenieSoftMiseAJour";
    /// <summary>Le service est publié dans {app}\service : le programme et ses réglages sont dans le dossier parent.</summary>
    private static readonly string DossierProgramme = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, ".."));
    private static readonly string DossierPrive = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "GenieSoft", "MiseAJour");

    protected override async Task ExecuteAsync(CancellationToken arret)
    {
        Directory.CreateDirectory(DossierPrive);
        while (!arret.IsCancellationRequested)
        {
            var securite = new PipeSecurity();
            securite.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.AuthenticatedUserSid, null), PipeAccessRights.ReadWrite, AccessControlType.Allow));
            securite.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null), PipeAccessRights.FullControl, AccessControlType.Allow));
            await using var canal = NamedPipeServerStreamAcl.Create(NomCanal, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous, 4096, 4096, securite);
            try
            {
                await canal.WaitForConnectionAsync(arret);
                using var lecteur = new StreamReader(canal, leaveOpen: true);
                await using var ecrivain = new StreamWriter(canal, leaveOpen: true) { AutoFlush = true };
                var ligne = await lecteur.ReadLineAsync(arret);
                var accepte = await TraiterAsync(ligne, arret);
                await ecrivain.WriteLineAsync(accepte ? "OK" : "REFUS");
            }
            catch (OperationCanceledException) { return; }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or HttpRequestException or JsonException)
            {
                journal.LogWarning(ex, "Demande de mise à jour non traitée.");
            }
        }
    }

    private async Task<bool> TraiterAsync(string? ligne, CancellationToken ct)
    {
        if (RegleDemande.Lire(ligne) is not { } demande || !File.Exists(demande.Chemin)) return false;

        // Le fichier de l'utilisateur pourrait être remplacé après vérification : on travaille sur une copie privée.
        var copie = Path.Combine(DossierPrive, Path.GetFileName(demande.Chemin));
        File.Copy(demande.Chemin, copie, overwrite: true);

        var annonce = await LireAnnonceAsync(ct);
        if (annonce is null || annonce.Derniere != demande.Version || !RegleDemande.EstPlusRecente(annonce.Derniere, VersionInstallee()))
            return Refuser(copie, "version non annoncée par le serveur ou pas plus récente");

        await using (var flux = File.OpenRead(copie))
            if (!Convert.ToHexString(await SHA256.HashDataAsync(flux, ct)).Equals(annonce.Empreinte, StringComparison.OrdinalIgnoreCase))
                return Refuser(copie, "empreinte différente de celle annoncée");

        // Audit S2 : la signature GenieSoft (clé publique figée dans ce service) est OBLIGATOIRE ; elle couvre version + empreinte.
        if (!GenieSoft.MiseAJour.SignatureMiseAJour.Verifier(annonce.Derniere, annonce.Empreinte, annonce.Signature))
            return Refuser(copie, "annonce non signée par GenieSoft");
        // Authenticode devient facultatif (pas de certificat payant) : un fichier signé doit l'être valablement, un fichier non signé passe.
        if (!AuthenticodeAcceptable(copie)) return Refuser(copie, "signature Authenticode invalide");

        journal.LogInformation("Installation de la version {Version}.", demande.Version);
        // Lancé par le service (compte système) : le logiciel n'est pas rouvert ici, il le sera à la prochaine ouverture.
        Process.Start(new ProcessStartInfo(copie, "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART") { UseShellExecute = false });
        return true;
    }

    private bool Refuser(string copie, string raison)
    {
        journal.LogWarning("Mise à jour refusée : {Raison}.", raison);
        File.Delete(copie);
        return false;
    }

    private sealed record Annonce(string Derniere, string Minimale, string Adresse, string Empreinte, string Nouveautes, string Signature = "");

    /// <summary>L'adresse du serveur est celle livrée avec le programme (Program Files, non modifiable par l'utilisateur).</summary>
    private static async Task<Annonce?> LireAnnonceAsync(CancellationToken ct)
    {
        var reglages = Path.Combine(DossierProgramme, "client.settings.json");
        using var doc = JsonDocument.Parse(await File.ReadAllTextAsync(reglages, ct));
        var adresse = doc.RootElement.GetProperty("ApiBaseUrl").GetString();
        if (adresse is null || !adresse.StartsWith("https://", StringComparison.Ordinal)) return null;
        using var client = new HttpClient { BaseAddress = new Uri(adresse.TrimEnd('/') + "/"), Timeout = TimeSpan.FromSeconds(30) };
        return await client.GetFromJsonAsync<Annonce>("api/version-poste", ct);
    }

    private static string? VersionInstallee()
    {
        var exe = Path.Combine(DossierProgramme, "GenieSoft.Client.Desktop.exe");
        return File.Exists(exe) ? FileVersionInfo.GetVersionInfo(exe).ProductVersion?.Split('+')[0] : null;
    }

    // --- Vérification Authenticode (WinVerifyTrust), sans dépendance supplémentaire ---
    private static readonly Guid ActionVerificationGenerique = new("00AAC56B-CD44-11d0-8CC2-00C04FC295EE");

    /// <summary>TRUST_E_NOSIGNATURE : le fichier ne porte aucune signature Authenticode.</summary>
    private const int SansSignatureAuthenticode = unchecked((int)0x800B0100);

    private static bool AuthenticodeAcceptable(string fichier)
    {
        var infoFichier = new WinTrustFileInfo { cbStruct = (uint)Marshal.SizeOf<WinTrustFileInfo>(), pcwszFilePath = fichier };
        var pInfo = Marshal.AllocHGlobal(Marshal.SizeOf<WinTrustFileInfo>());
        try
        {
            Marshal.StructureToPtr(infoFichier, pInfo, false);
            var donnees = new WinTrustData
            {
                cbStruct = (uint)Marshal.SizeOf<WinTrustData>(), dwUIChoice = 2 /* aucune interface */, fdwRevocationChecks = 0,
                dwUnionChoice = 1 /* fichier */, pFile = pInfo, dwStateAction = 0, dwProvFlags = 0x80 /* révocation de toute la chaîne */,
            };
            var action = ActionVerificationGenerique;
            var resultat = WinVerifyTrust(IntPtr.Zero, ref action, ref donnees);
            return resultat == 0 || resultat == SansSignatureAuthenticode;
        }
        finally
        {
            Marshal.FreeHGlobal(pInfo);
        }
    }

    [DllImport("wintrust.dll", CharSet = CharSet.Unicode)]
    private static extern int WinVerifyTrust(IntPtr hwnd, ref Guid action, ref WinTrustData data);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct WinTrustFileInfo
    {
        public uint cbStruct;
        public string pcwszFilePath;
        public IntPtr hFile;
        public IntPtr pgKnownSubject;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct WinTrustData
    {
        public uint cbStruct;
        public IntPtr pPolicyCallbackData;
        public IntPtr pSIPClientData;
        public uint dwUIChoice;
        public uint fdwRevocationChecks;
        public uint dwUnionChoice;
        public IntPtr pFile;
        public uint dwStateAction;
        public IntPtr hWVTStateData;
        public IntPtr pwszURLReference;
        public uint dwProvFlags;
        public uint dwUIContext;
        public IntPtr pSignatureSettings;
    }
}
