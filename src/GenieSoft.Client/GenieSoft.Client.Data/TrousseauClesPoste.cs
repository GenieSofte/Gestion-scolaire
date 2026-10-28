using Microsoft.AspNetCore.DataProtection;

namespace GenieSoft.Client.Data;

/// <summary>
/// Trousseau Data Protection du poste (clé de la base locale, session « rester connecté »). Sans réglage, Data Protection écrit les clés
/// du trousseau en clair (« the key below is in an unencrypted form ») : une copie du dossier de données suffisait à tout déchiffrer.
/// Depuis le tour de sécurité d'avant l'installateur (2026-10-28), sous Windows, le trousseau est scellé par DPAPI au compte Windows de
/// l'utilisateur : une copie du dossier reste illisible depuis un autre compte ou un autre PC. Ailleurs (Linux, macOS : développement),
/// rien ne change.
///
/// Un trousseau scellé vit sous des noms à lui (<see cref="Nommer"/>) : il ne réutilise jamais une clé écrite en clair avant lui.
/// </summary>
public sealed record TrousseauClesPoste(string Suffixe, Action<IDataProtectionBuilder> Configurer)
{
    public static TrousseauClesPoste SansProtection { get; } = new("", _ => { });

    private static readonly TrousseauClesPoste ScelleParWindows = new("-windows", builder =>
    {
        if (OperatingSystem.IsWindows()) builder.ProtectKeysWithDpapi();
    });

    public static TrousseauClesPoste Actuel => OperatingSystem.IsWindows() ? ScelleParWindows : SansProtection;

    public bool EstScelle => Suffixe.Length > 0;

    /// <summary>"cles-protection" → "cles-protection-windows", "cle-base-locale.dat" → "cle-base-locale-windows.dat".</summary>
    public string Nommer(string nom) => Path.GetFileNameWithoutExtension(nom) + Suffixe + Path.GetExtension(nom);

    public IDataProtector Protecteur(string dossierCles, string objectif)
    {
        Directory.CreateDirectory(dossierCles);
        return DataProtectionProvider.Create(new DirectoryInfo(dossierCles), Configurer).CreateProtector(objectif);
    }

    /// <summary>Supprime ce qu'un poste avait rangé sous <paramref name="nom"/> avant le trousseau scellé (dossier ou fichier).</summary>
    public void SupprimerAncien(string dossierDonnees, string nom)
    {
        if (!EstScelle) return;
        var chemin = Path.Combine(dossierDonnees, nom);
        if (Directory.Exists(chemin)) Directory.Delete(chemin, recursive: true);
        else if (File.Exists(chemin)) File.Delete(chemin);
    }
}
