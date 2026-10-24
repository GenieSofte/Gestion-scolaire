using System.Security.Cryptography;

namespace DashboardControle.Web.Services;

/// <summary>Codes à 6 chiffres basés sur le temps (TOTP, RFC 6238 ; HMAC-SHA1, périodes de 30 s), ceux des applications d'authentification.
/// Écrit ici plutôt qu'importé : une vingtaine de lignes, vérifiées sur les vecteurs de la norme (CodeTotpTests).</summary>
public static class CodeTotp
{
    public const string Emetteur = "GénieSchool Contrôle";

    private const int Chiffres = 6;
    private const int PeriodeSecondes = 30;
    private const string AlphabetBase32 = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

    /// <summary>20 octets aléatoires (160 bits, la taille recommandée par la RFC 4226), en Base32 sans remplissage.</summary>
    public static string GenererSecret() => EncoderBase32(RandomNumberGenerator.GetBytes(20));

    public static string Calculer(string secretBase32, DateTimeOffset instant) =>
        CalculerPourPeriode(DecoderBase32(secretBase32), Periode(instant));

    /// <summary>Le numéro de la période du code si la saisie est le code de cette période ou d'une voisine (horloge du téléphone en avance ou
    /// en retard de 30 s) ; null sinon. Le numéro sert à refuser qu'un même code serve deux fois.</summary>
    public static long? Verifier(string secretBase32, string? saisie, DateTimeOffset instant)
    {
        var code = new string((saisie ?? string.Empty).Where(c => !char.IsWhiteSpace(c)).ToArray());
        if (code.Length != Chiffres || !code.All(char.IsAsciiDigit)) return null;

        var cle = DecoderBase32(secretBase32);
        var actuelle = Periode(instant);
        for (var decalage = -1; decalage <= 1; decalage++)
        {
            var periode = actuelle + decalage;
            if (CryptographicOperations.FixedTimeEquals(
                    System.Text.Encoding.ASCII.GetBytes(CalculerPourPeriode(cle, periode)), System.Text.Encoding.ASCII.GetBytes(code)))
            {
                return periode;
            }
        }

        return null;
    }

    /// <summary>Adresse « otpauth:// » lue par les applications d'authentification (code QR ou lien sur téléphone).</summary>
    public static string AdresseConfiguration(string secretBase32, string compte)
    {
        var emetteur = Uri.EscapeDataString(Emetteur);
        return $"otpauth://totp/{emetteur}:{Uri.EscapeDataString(compte)}?secret={secretBase32}&issuer={emetteur}&algorithm=SHA1&digits={Chiffres}&period={PeriodeSecondes}";
    }

    /// <summary>« JBSW Y3DP EHPK 3PXP » : le secret par groupes de quatre, pour la saisie manuelle dans l'application.</summary>
    public static string FormaterPourSaisie(string secretBase32) =>
        string.Join(' ', Enumerable.Range(0, (secretBase32.Length + 3) / 4).Select(i => secretBase32.Substring(i * 4, Math.Min(4, secretBase32.Length - (i * 4)))));

    private static long Periode(DateTimeOffset instant) => instant.ToUnixTimeSeconds() / PeriodeSecondes;

    private static string CalculerPourPeriode(byte[] cle, long periode)
    {
        var compteur = BitConverter.GetBytes(periode);
        if (BitConverter.IsLittleEndian) Array.Reverse(compteur);

        var empreinte = HMACSHA1.HashData(cle, compteur);
        var decalage = empreinte[^1] & 0x0F;
        var binaire = ((empreinte[decalage] & 0x7F) << 24) | (empreinte[decalage + 1] << 16) | (empreinte[decalage + 2] << 8) | empreinte[decalage + 3];
        return (binaire % 1_000_000).ToString("D6");
    }

    private static string EncoderBase32(byte[] octets)
    {
        var resultat = new System.Text.StringBuilder();
        int tampon = 0, bits = 0;
        foreach (var octet in octets)
        {
            tampon = (tampon << 8) | octet;
            bits += 8;
            while (bits >= 5)
            {
                resultat.Append(AlphabetBase32[(tampon >> (bits - 5)) & 0x1F]);
                bits -= 5;
            }
        }

        if (bits > 0) resultat.Append(AlphabetBase32[(tampon << (5 - bits)) & 0x1F]);
        return resultat.ToString();
    }

    private static byte[] DecoderBase32(string texte)
    {
        var propre = texte.Trim().TrimEnd('=').Replace(" ", string.Empty).ToUpperInvariant();
        var octets = new List<byte>();
        int tampon = 0, bits = 0;
        foreach (var caractere in propre)
        {
            var valeur = AlphabetBase32.IndexOf(caractere);
            if (valeur < 0) throw new FormatException("Secret de double authentification invalide (Base32 attendu).");
            tampon = (tampon << 5) | valeur;
            bits += 5;
            if (bits >= 8)
            {
                octets.Add((byte)((tampon >> (bits - 8)) & 0xFF));
                bits -= 8;
            }
        }

        return octets.ToArray();
    }
}
