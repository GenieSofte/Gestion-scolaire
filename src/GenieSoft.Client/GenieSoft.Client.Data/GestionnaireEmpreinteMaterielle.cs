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
/// repli dégradé sur /etc/machine-id ou une chaîne vide, sans vraie protection.
/// Non infalsifiable (un utilisateur déterminé peut modifier son registre) : élimine
/// seulement le cas trivial visé, copier un dossier d'installation sur un autre PC.
/// </summary>
public static class GestionnaireEmpreinteMaterielle
{
    public static string Calculer() => CalculerDepuisSource(LireSourceStable());

    /// <summary>Partie pure de <see cref="Calculer"/>, isolée pour être testable sans
    /// dépendre de l'OS/du registre (<see cref="LireSourceStable"/> ne peut pas être forcée
    /// sur la branche "aucune source stable" depuis un test unitaire). Corrige Important #1
    /// (2e revue finale du 2026-10-13) : hashait inconditionnellement <paramref
    /// name="source"/>, y compris quand <see cref="LireSourceStable"/> renvoyait déjà
    /// string.Empty (le repli "aucune source stable" de Task 16) — produisant le hash
    /// CONSTANT de la chaîne vide (une valeur réelle, non vide, 64 caractères), jamais une
    /// empreinte réellement vide. Cela annulait tout l'effet du repli :
    /// Appareil.EnregistrerContact ne traite comme "rien à communiquer" qu'une empreinte
    /// IsNullOrWhiteSpace, jamais déclenchée par un hash non-vide. Public pour rester
    /// testable directement sans dépendre de l'environnement d'exécution.</summary>
    public static string CalculerDepuisSource(string source)
    {
        if (string.IsNullOrEmpty(source))
        {
            return string.Empty;
        }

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
        // vraie protection, et pas de valeur stable disponible sur ce poste — une chaîne
        // vide, jamais un GUID généré à chaque démarrage (ce qui serait PIRE que l'ancien
        // appareil-id.txt qu'elle remplace : un GUID différent à chaque lancement de
        // l'application déclencherait à tort un cycle "empreinte secondaire" côté serveur
        // sur toute machine sans accès au registre/à machine-id — Important #3 de la revue
        // finale du 2026-10-13). Une empreinte vide est déjà traitée comme "rien à
        // communiquer" par Appareil.EnregistrerContact (IsNullOrWhiteSpace).
        return string.Empty;
    }
}
