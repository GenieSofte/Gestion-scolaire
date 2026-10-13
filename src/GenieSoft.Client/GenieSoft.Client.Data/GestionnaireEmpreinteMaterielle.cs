using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Win32;

namespace GenieSoft.Client.Data;

/// <summary>
/// Calcule une empreinte matérielle stable, RECALCULÉE À CHAQUE APPEL (jamais mise en
/// cache dans un fichier à côté de la base locale — ce serait reproduire exactement le
/// défaut de GestionnaireAppareil.appareil-id.txt, qui voyage avec une simple copie de
/// dossier et ne protège donc rien). Plateforme cible réelle de déploiement : Windows
/// (voir GenieSoft-Windows.zip) — MachineGuid, stable tant que Windows n'est pas
/// réinstallé. Linux/macOS (environnement de développement, pas la cible commerciale) :
/// repli dégradé sur /etc/machine-id ou un GUID mis en cache, sans vraie protection.
/// Non infalsifiable (un utilisateur déterminé peut modifier son registre) : élimine
/// seulement le cas trivial visé, copier un dossier d'installation sur un autre PC.
/// </summary>
public static class GestionnaireEmpreinteMaterielle
{
    public static string Calculer()
    {
        var source = LireSourceStable();
        var octets = SHA256.HashData(Encoding.UTF8.GetBytes(source));
        return Convert.ToHexStringLower(octets);
    }

    private static string LireSourceStable()
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            try
            {
                using var cle = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Cryptography");
                if (cle?.GetValue("MachineGuid") is string machineGuid && !string.IsNullOrWhiteSpace(machineGuid))
                {
                    return machineGuid;
                }
            }
            catch (Exception e) when (e is UnauthorizedAccessException or System.Security.SecurityException)
            {
                // Repli ci-dessous.
            }
        }
        else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
        {
            try
            {
                if (File.Exists("/etc/machine-id"))
                {
                    var id = File.ReadAllText("/etc/machine-id").Trim();
                    if (!string.IsNullOrWhiteSpace(id))
                    {
                        return id;
                    }
                }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                // Repli ci-dessous.
            }
        }

        // Repli dégradé (macOS, ou Windows/Linux sans accès au premier moyen) : pas de
        // vraie protection, mais Calculer() doit toujours renvoyer une valeur stable sur
        // CE poste plutôt que d'échouer. Mémorisé en mémoire pour tout le processus — un
        // GUID DIFFÉRENT à chaque appel casserait la comparaison d'empreinte côté serveur
        // à chaque cycle de synchronisation.
        return _repliEnMemoire.Value;
    }

    private static readonly Lazy<string> _repliEnMemoire = new(() => Guid.NewGuid().ToString());
}
