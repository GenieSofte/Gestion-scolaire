using System;
using System.Security.Cryptography;
using System.Text;

namespace GenieSoft.MiseAJour;

/// <summary>Audit S2/S5 : chaque version est signée (ECDSA P-256, SHA-256) avec la clé privée de GenieSoft, gardée HORS du serveur.
/// Le service et le poste vérifient avec la clé publique ci-dessous, figée à la compilation : un serveur piraté peut changer
/// le fichier et son empreinte, jamais produire une signature valide. Fichier partagé (lié dans le poste).</summary>
public static class SignatureMiseAJour
{
    /// <summary>Clé publique (SubjectPublicKeyInfo, base64). Écrite par scripts/production/creer-cle-mise-a-jour.sh.
    /// Vide tant que la clé n'est pas créée : AUCUNE mise à jour automatique n'est alors acceptée (refus par défaut).</summary>
    public const string ClePublique = "MFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAEMUiSNoOFcPwkK751BFmQHRv14TLDMlYspPYAAtdQx2e39/WI+9a0uAMJY8EDT/X4J57QLsA2BvK5PEj5pPYIfQ==";

    /// <summary>Ce qui est signé : la version ET l'empreinte, pour qu'une vieille version signée ne passe pas pour une nouvelle.</summary>
    public static byte[] Message(string version, string empreinteSha256) =>
        Encoding.UTF8.GetBytes($"GenieSoft-MAJ|{version.Trim()}|{empreinteSha256.Trim().ToUpperInvariant()}");

    public static bool Verifier(string? version, string? empreinteSha256, string? signatureBase64) =>
        Verifier(version, empreinteSha256, signatureBase64, ClePublique);

    public static bool Verifier(string? version, string? empreinteSha256, string? signatureBase64, string clePubliqueBase64)
    {
        if (string.IsNullOrWhiteSpace(version) || string.IsNullOrWhiteSpace(empreinteSha256)
            || string.IsNullOrWhiteSpace(signatureBase64) || string.IsNullOrWhiteSpace(clePubliqueBase64))
            return false;
        try
        {
            using var cle = ECDsa.Create();
            cle.ImportSubjectPublicKeyInfo(Convert.FromBase64String(clePubliqueBase64), out _);
            var signature = Convert.FromBase64String(signatureBase64.Trim());
            var message = Message(version, empreinteSha256);
            // Format IEEE P1363 (celui de SignData en .NET) ; DER accepté aussi (signature produite par openssl).
            return cle.VerifyData(message, signature, HashAlgorithmName.SHA256)
                || cle.VerifyData(message, signature, HashAlgorithmName.SHA256, DSASignatureFormat.Rfc3279DerSequence);
        }
        catch (FormatException) { return false; }
        catch (CryptographicException) { return false; }
    }
}
